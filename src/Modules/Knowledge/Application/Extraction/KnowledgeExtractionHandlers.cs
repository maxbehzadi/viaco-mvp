using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Application.Extraction;

public sealed record EvidenceSpan(
    Guid EvidenceId,
    string SourceUri,
    int StartOffset,
    int EndOffset,
    string Excerpt);

public sealed record ExtractedKnowledgeCandidate(
    Guid CaptureId,
    Guid ProposalId,
    KnowledgeLifecycleState State,
    string Problem,
    string Context,
    string? RootCause,
    string Solution,
    string ProductKey,
    string FeatureKey,
    IReadOnlyList<EvidenceSpan> EvidenceSpans,
    decimal ConfidenceScore,
    ProposalRiskLevel RiskLevel);

public interface IKnowledgeExtractionAdapter
{
    Task<ExtractedKnowledgeCandidate> ExtractAsync(
        Guid captureId,
        string sanitizedUntrustedText,
        string productKey,
        string featureKey,
        CancellationToken cancellationToken = default);
}

public sealed class MockKnowledgeExtractionAdapter : IKnowledgeExtractionAdapter
{
    public Task<ExtractedKnowledgeCandidate> ExtractAsync(
        Guid captureId,
        string sanitizedUntrustedText,
        string productKey,
        string featureKey,
        CancellationToken cancellationToken = default)
    {
        var text = sanitizedUntrustedText.Trim();
        var length = Math.Max(1, text.Length);

        var problem = ExtractSection(text, "Problem:", "Ursache:", "Lösung:")
            ?? (text.Length > 140 ? text[..140] : text);
        var rootCause = ExtractSection(text, "Ursache:", "Lösung:", "Solution:");
        var solution = ExtractSection(text, "Lösung:", null, null)
            ?? ExtractSection(text, "Solution:", null, null)
            ?? "Verifizierte Lösung aus Capture-Protokoll übernehmen und Konfiguration anpassen.";

        var evidenceId = Guid.NewGuid();
        var span = new EvidenceSpan(
            EvidenceId: evidenceId,
            SourceUri: $"capture://{captureId}",
            StartOffset: 0,
            EndOffset: length,
            Excerpt: text.Length > 200 ? text[..200] : text);

        var riskLevel = text.Contains("deadlock", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("security", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("oauth", StringComparison.OrdinalIgnoreCase)
            ? ProposalRiskLevel.High
            : ProposalRiskLevel.Medium;

        var candidate = new ExtractedKnowledgeCandidate(
            CaptureId: captureId,
            ProposalId: Guid.Empty,
            State: KnowledgeLifecycleState.TRIAGED,
            Problem: problem,
            Context: $"{productKey} / {featureKey}",
            RootCause: rootCause,
            Solution: solution,
            ProductKey: productKey,
            FeatureKey: featureKey,
            EvidenceSpans: [span],
            ConfidenceScore: 0.88m,
            RiskLevel: riskLevel);

        return Task.FromResult(candidate);
    }

    private static string? ExtractSection(string text, string startMarker, string? stop1, string? stop2)
    {
        var startIdx = text.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        if (startIdx < 0)
        {
            return null;
        }

        var contentStart = startIdx + startMarker.Length;
        var endIdx = text.Length;

        if (stop1 is not null)
        {
            var idx1 = text.IndexOf(stop1, contentStart, StringComparison.OrdinalIgnoreCase);
            if (idx1 >= 0) endIdx = Math.Min(endIdx, idx1);
        }

        if (stop2 is not null)
        {
            var idx2 = text.IndexOf(stop2, contentStart, StringComparison.OrdinalIgnoreCase);
            if (idx2 >= 0) endIdx = Math.Min(endIdx, idx2);
        }

        var slice = text[contentStart..endIdx].Trim();
        return string.IsNullOrWhiteSpace(slice) ? null : slice;
    }
}

public sealed class ExtractCaptureCandidateHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IKnowledgeExtractionAdapter extractionAdapter)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<ExtractedKnowledgeCandidate?> HandleAsync(
        Guid captureId,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var capture = await dataStore.CaptureSessions
            .FirstOrDefaultAsync(c => c.Id == captureId && c.TenantId == tenantContext.TenantId, cancellationToken);

        if (capture is null)
        {
            return null;
        }

        var proposal = await dataStore.KnowledgeProposals
            .FirstAsync(p => p.CaptureSessionId == capture.Id && p.TenantId == tenantContext.TenantId, cancellationToken);

        if (proposal.State != KnowledgeLifecycleState.SUBMITTED)
        {
            throw new InvalidOperationException(
                $"Capture proposal must be in SUBMITTED state before extraction (current: {proposal.State}).");
        }

        var redactedSource = PiiSecretRedactor.Redact(capture.RawText);
        // Build prompt-fenced representation for audit/adapter boundary; untrusted data can never control state transitions.
        _ = PiiSecretRedactor.BuildUntrustedExtractionPrompt(
            redactedSource,
            proposal.ProductKey,
            proposal.FeatureKey);

        var rawCandidate = await extractionAdapter.ExtractAsync(
            capture.Id,
            redactedSource,
            proposal.ProductKey,
            proposal.FeatureKey,
            cancellationToken);

        var validSpans = rawCandidate.EvidenceSpans
            .Where(s => s.EvidenceId != Guid.Empty && s.EndOffset > s.StartOffset && !string.IsNullOrWhiteSpace(s.SourceUri))
            .Select(s => s with { Excerpt = PiiSecretRedactor.Redact(s.Excerpt) })
            .ToList();

        var sanitizedProblem = PiiSecretRedactor.Redact(rawCandidate.Problem);
        var sanitizedContext = PiiSecretRedactor.Redact(rawCandidate.Context);
        var sanitizedSolution = PiiSecretRedactor.Redact(rawCandidate.Solution);

        // Enforce strict no-hallucination guardrail: never persist RootCause without grounded EvidenceSpan
        var verifiedRootCause = validSpans.Count > 0 && !string.IsNullOrWhiteSpace(rawCandidate.RootCause)
            ? PiiSecretRedactor.Redact(rawCandidate.RootCause)
            : null;

        var clampedConfidence = Math.Clamp(rawCandidate.ConfidenceScore, 0.0m, 1.0m);

        proposal.ApplyExtraction(
            sanitizedProblem,
            sanitizedContext,
            verifiedRootCause,
            sanitizedSolution,
            rawCandidate.ProductKey,
            rawCandidate.FeatureKey,
            clampedConfidence,
            rawCandidate.RiskLevel);
        proposal.SetEvidenceSpansJson(JsonSerializer.Serialize(validSpans, SerializerOptions));

        proposal.TransitionTo(KnowledgeLifecycleState.TRIAGED);
        capture.SetState(KnowledgeLifecycleState.TRIAGED);

        await dataStore.SaveChangesAsync(cancellationToken);

        return new ExtractedKnowledgeCandidate(
            CaptureId: capture.Id,
            ProposalId: proposal.Id,
            State: proposal.State,
            Problem: sanitizedProblem,
            Context: sanitizedContext,
            RootCause: verifiedRootCause,
            Solution: sanitizedSolution,
            ProductKey: proposal.ProductKey,
            FeatureKey: proposal.FeatureKey,
            EvidenceSpans: validSpans,
            ConfidenceScore: clampedConfidence,
            RiskLevel: proposal.RiskLevel);
    }
}
