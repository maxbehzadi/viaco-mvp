using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Application.Voice;

public sealed record CreateVoiceUploadIntentRequest(
    string FileName,
    string ContentType,
    bool VoiceConsentGranted,
    int DurationSeconds);

public sealed record VoiceUploadIntentResult(
    Guid CaptureId,
    string UploadUri,
    string EncryptionAlgorithm,
    string EncryptionKeyId,
    string RetentionPolicy,
    string DraftTranscript);

public sealed record ConfirmTranscriptRequest(string EditedTranscript);

public sealed record TranscriptConfirmedResult(
    Guid CaptureId,
    Guid ProposalId,
    KnowledgeLifecycleState State,
    string ConfirmedTranscript,
    bool AudioBlobPurged,
    DateTimeOffset ConfirmedAtUtc);

public interface ISttTranscriptionAdapter
{
    Task<string> TranscribeAsync(
        Guid tenantId,
        Guid captureId,
        string fileName,
        int durationSeconds,
        CancellationToken cancellationToken = default);
}

public sealed class MockSttTranscriptionAdapter : ISttTranscriptionAdapter
{
    public Task<string> TranscribeAsync(
        Guid tenantId,
        Guid captureId,
        string fileName,
        int durationSeconds,
        CancellationToken cancellationToken = default)
    {
        var transcript =
            $"Sprachnotiz ({fileName}, {durationSeconds}s): Beim Deployment von VIACO Platform trat eine PostgreSQL Lock-Wartezeit auf; durch Retry-Backoff und Query-Timeout wurde das Problem behoben.";
        return Task.FromResult(transcript);
    }
}

public sealed class CreateVoiceUploadIntentHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    ISttTranscriptionAdapter sttAdapter)
{
    public async Task<VoiceUploadIntentResult?> HandleAsync(
        Guid captureId,
        CreateVoiceUploadIntentRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        if (!request.VoiceConsentGranted)
        {
            throw new ArgumentException("Explicit GDPR voice recording consent is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new ArgumentException("FileName is required.", nameof(request));
        }

        var capture = await dataStore.CaptureSessions
            .FirstOrDefaultAsync(c => c.Id == captureId && c.TenantId == tenantContext.TenantId, cancellationToken);

        if (capture is null)
        {
            return null;
        }

        var keyId = $"kms-{tenantContext.TenantId:N}"[..16];
        var storageUri = $"minio://viaco-media/{tenantContext.TenantId}/{capture.Id}/{request.FileName.Trim()}";
        var draftTranscript = await sttAdapter.TranscribeAsync(
            tenantContext.TenantId,
            capture.Id,
            request.FileName,
            request.DurationSeconds,
            cancellationToken);

        capture.AttachVoiceUpload(storageUri, keyId, draftTranscript, DateTimeOffset.UtcNow);
        await dataStore.SaveChangesAsync(cancellationToken);

        return new VoiceUploadIntentResult(
            capture.Id,
            UploadUri: $"http://localhost:9000/viaco-media/{tenantContext.TenantId}/{capture.Id}?enc=aes256gcm",
            EncryptionAlgorithm: "AES-256-GCM",
            EncryptionKeyId: keyId,
            RetentionPolicy: "PURGE_ON_TRANSCRIPT_CONFIRM",
            DraftTranscript: draftTranscript);
    }
}

public sealed class ConfirmCaptureTranscriptHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<TranscriptConfirmedResult?> HandleAsync(
        Guid captureId,
        ConfirmTranscriptRequest request,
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

        var now = DateTimeOffset.UtcNow;
        capture.ConfirmTranscriptAndPurgeAudio(request.EditedTranscript, now);
        if (proposal.State == KnowledgeLifecycleState.DRAFT)
        {
            proposal.TransitionTo(KnowledgeLifecycleState.SUBMITTED);
        }

        await dataStore.SaveChangesAsync(cancellationToken);

        return new TranscriptConfirmedResult(
            capture.Id,
            proposal.Id,
            proposal.State,
            capture.RawText,
            AudioBlobPurged: capture.AudioStorageUri is null && capture.AudioBlobPurgedAtUtc.HasValue,
            ConfirmedAtUtc: now);
    }
}
