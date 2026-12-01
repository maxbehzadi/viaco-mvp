using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Application.Extraction;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Application.Review;

public sealed record ApproveProposalRequest(
    string[]? StepKeys = null,
    Guid? SupersedesRevisionId = null,
    string? OverrideTitle = null,
    string? OverrideProblem = null,
    string? OverrideSolution = null);

public sealed record ApproveProposalResult(
    Guid ProposalId,
    Guid? RevisionId,
    Guid? KnowledgeUnitId,
    int RevisionNo,
    string Status);

public sealed record RejectProposalRequest(string Reason);

public sealed class ApproveKnowledgeProposalHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<ApproveProposalResult?> HandleAsync(
        Guid proposalId,
        ApproveProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var isReviewerRole = string.Equals(tenantContext.Role, ViacoRoles.SmeReviewer, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(tenantContext.Role, ViacoRoles.PeopleManager, StringComparison.OrdinalIgnoreCase) ||
                             tenantContext.AclGroups.Contains("sme:review");
        if (!isReviewerRole)
        {
            throw new ForbiddenAccessException("Reviewer role or 'sme:review' permission is required to approve proposals.");
        }

        var proposal = await dataStore.KnowledgeProposals
            .FirstOrDefaultAsync(p => p.Id == proposalId && p.TenantId == tenantContext.TenantId, cancellationToken);

        if (proposal is null)
        {
            return null;
        }

        if (proposal.RiskLevel == ProposalRiskLevel.High && proposal.AuthorUserId == tenantContext.UserId)
        {
            throw new ForbiddenAccessException("Self-approval of high-risk knowledge proposals is forbidden.");
        }

        if (proposal.State == KnowledgeLifecycleState.TRIAGED)
        {
            proposal.TransitionTo(KnowledgeLifecycleState.IN_REVIEW);
        }
        else if (proposal.State != KnowledgeLifecycleState.IN_REVIEW &&
                 proposal.State != KnowledgeLifecycleState.NEEDS_RECONCILIATION)
        {
            throw new InvalidOperationException(
                $"Proposal must be TRIAGED, IN_REVIEW, or NEEDS_RECONCILIATION before approval (current: {proposal.State}).");
        }

        var effectiveTitle = !string.IsNullOrWhiteSpace(request.OverrideTitle)
            ? request.OverrideTitle.Trim()
            : proposal.Title;
        var effectiveProblem = !string.IsNullOrWhiteSpace(request.OverrideProblem)
            ? request.OverrideProblem.Trim()
            : (proposal.Problem ?? proposal.Title);
        var effectiveSolution = !string.IsNullOrWhiteSpace(request.OverrideSolution)
            ? request.OverrideSolution.Trim()
            : (proposal.Solution ?? string.Empty);

        // Conflict detection when SupersedesRevisionId is not specified
        if (!request.SupersedesRevisionId.HasValue)
        {
            var conflicting = await dataStore.KnowledgeRevisions
                .Where(r => r.TenantId == tenantContext.TenantId &&
                            r.Status == "PUBLISHED" &&
                            r.ProductKey == proposal.ProductKey &&
                            r.FeatureKey == proposal.FeatureKey)
                .ToListAsync(cancellationToken);

            var hasConflict = conflicting.Any(r =>
                string.Equals(r.Problem.Trim(), effectiveProblem.Trim(), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(r.Solution.Trim(), effectiveSolution.Trim(), StringComparison.OrdinalIgnoreCase));

            if (hasConflict)
            {
                if (proposal.State != KnowledgeLifecycleState.NEEDS_RECONCILIATION)
                {
                    proposal.TransitionTo(KnowledgeLifecycleState.NEEDS_RECONCILIATION);
                }

                await dataStore.SaveChangesAsync(cancellationToken);
                return new ApproveProposalResult(proposal.Id, null, null, 0, proposal.State.ToString());
            }
        }

        var knowledgeUnitId = Guid.NewGuid();
        var revisionNo = 1;

        if (request.SupersedesRevisionId.HasValue)
        {
            var superseded = await dataStore.KnowledgeRevisions
                .FirstOrDefaultAsync(
                    r => r.Id == request.SupersedesRevisionId.Value && r.TenantId == tenantContext.TenantId,
                    cancellationToken)
                ?? throw new InvalidOperationException("Superseded revision not found for tenant.");

            superseded.MarkSuperseded();
            knowledgeUnitId = superseded.KnowledgeUnitId;
            revisionNo = superseded.RevisionNo + 1;

            var tombstone = new SourceDeletedEvent(
                tenantContext.TenantId,
                superseded.Id,
                $"Superseded by revision {revisionNo}",
                DateTimeOffset.UtcNow);
            await outboxPublisher.EnqueueAsync(
                DomainEventEnvelope.Create(
                    tenantContext.TenantId,
                    "SourceDeleted",
                    tombstone,
                    idempotencyKey: $"superseded-{superseded.Id}-{revisionNo}"),
                cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        var stepKeys = request.StepKeys is { Length: > 0 }
            ? request.StepKeys
            : ["step-6-technical"];

        proposal.RecordApproval(tenantContext.UserId, now);
        proposal.TransitionTo(KnowledgeLifecycleState.APPROVED);
        proposal.TransitionTo(KnowledgeLifecycleState.PUBLISHED);

        var sourceUri = $"capture://{proposal.CaptureSessionId}";
        var lineRange = "L1-L40";

        var revision = new KnowledgeRevision(
            Guid.NewGuid(),
            tenantContext.TenantId,
            knowledgeUnitId,
            revisionNo,
            effectiveTitle,
            effectiveProblem,
            proposal.RootCause,
            effectiveSolution,
            proposal.ProductKey,
            proposal.FeatureKey,
            proposal.AllowedAclGroups,
            stepKeys,
            proposal.AuthorUserId,
            tenantContext.UserId,
            request.SupersedesRevisionId,
            sourceUri,
            lineRange,
            now);

        dataStore.AddEntity(revision);

        if (!string.IsNullOrWhiteSpace(proposal.EvidenceSpansJson))
        {
            var spans = JsonSerializer.Deserialize<List<EvidenceSpan>>(proposal.EvidenceSpansJson, SerializerOptions) ?? [];
            foreach (var span in spans)
            {
                dataStore.AddEntity(new KnowledgeEvidence(
                    span.EvidenceId == Guid.Empty ? Guid.NewGuid() : span.EvidenceId,
                    tenantContext.TenantId,
                    revision.Id,
                    span.SourceUri,
                    span.StartOffset,
                    span.EndOffset,
                    span.Excerpt));
            }
        }

        await dataStore.SaveChangesAsync(cancellationToken);

        var contentText = $"Problem: {revision.Problem}\n" +
                          (string.IsNullOrWhiteSpace(revision.RootCause) ? string.Empty : $"Ursache: {revision.RootCause}\n") +
                          $"Lösung: {revision.Solution}";

        var publishedEvent = new KnowledgeRevisionPublishedEvent(
            revision.Id,
            revision.TenantId,
            revision.KnowledgeUnitId,
            revision.RevisionNo,
            revision.Title,
            contentText,
            revision.ProductKey,
            revision.FeatureKey,
            revision.AllowedAclGroups.ToArray(),
            revision.StepKeys.ToArray(),
            revision.ApprovedByUserId,
            revision.SupersedesRevisionId,
            revision.SourceUri,
            revision.LineRange,
            revision.PublishedAtUtc);

        await outboxPublisher.EnqueueAsync(
            DomainEventEnvelope.Create(
                tenantContext.TenantId,
                "KnowledgeRevisionPublished",
                publishedEvent,
                idempotencyKey: $"rev-pub-{revision.Id}"),
            cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return new ApproveProposalResult(
            proposal.Id,
            revision.Id,
            revision.KnowledgeUnitId,
            revision.RevisionNo,
            revision.Status);
    }
}

public sealed class RejectKnowledgeProposalHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<ApproveProposalResult?> HandleAsync(
        Guid proposalId,
        RejectProposalRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var proposal = await dataStore.KnowledgeProposals
            .FirstOrDefaultAsync(p => p.Id == proposalId && p.TenantId == tenantContext.TenantId, cancellationToken);

        if (proposal is null)
        {
            return null;
        }

        proposal.RecordRejection(request.Reason);
        proposal.TransitionTo(KnowledgeLifecycleState.REJECTED);
        await dataStore.SaveChangesAsync(cancellationToken);

        return new ApproveProposalResult(proposal.Id, null, null, 0, proposal.State.ToString());
    }
}

public sealed class PublishedKnowledgeReadStore(IKnowledgeDataStore dataStore) : IPublishedKnowledgeReadStore
{
    public async Task<KnowledgeRevisionDto?> GetRevisionAsync(
        Guid tenantId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        var rev = await dataStore.KnowledgeRevisions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == revisionId, cancellationToken);

        return rev is null ? null : Map(rev);
    }

    public async Task<IReadOnlyList<KnowledgeRevisionDto>> GetPublishedRevisionsAsync(
        Guid tenantId,
        IReadOnlyCollection<string> userAclGroups,
        CancellationToken cancellationToken = default)
    {
        var all = await dataStore.KnowledgeRevisions
            .IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId && r.Status == "PUBLISHED")
            .OrderByDescending(r => r.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        return all
            .Where(r => r.AllowedAclGroups.Count == 0 ||
                        r.AllowedAclGroups.Any(g => userAclGroups.Contains(g, StringComparer.OrdinalIgnoreCase)))
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<KnowledgeRevisionDto>> GetRevisionsByIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> revisionIds,
        IReadOnlyCollection<string> userAclGroups,
        CancellationToken cancellationToken = default)
    {
        if (revisionIds.Count == 0)
        {
            return [];
        }

        var rows = await dataStore.KnowledgeRevisions
            .IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId &&
                        revisionIds.Contains(r.Id) &&
                        r.Status != "REVOKED")
            .ToListAsync(cancellationToken);

        return rows
            .Where(r => r.AllowedAclGroups.Count == 0 ||
                        r.AllowedAclGroups.Any(g => userAclGroups.Contains(g, StringComparer.OrdinalIgnoreCase)))
            .Select(Map)
            .ToList();
    }

    private static KnowledgeRevisionDto Map(KnowledgeRevision r) => new(
        r.Id,
        r.TenantId,
        r.KnowledgeUnitId,
        r.RevisionNo,
        r.Title,
        r.Problem,
        r.RootCause,
        r.Solution,
        r.ProductKey,
        r.FeatureKey,
        r.AllowedAclGroups.ToArray(),
        r.StepKeys.ToArray(),
        r.AuthorUserId,
        r.ApprovedByUserId,
        r.Status,
        r.SupersedesRevisionId,
        r.SourceUri,
        r.LineRange,
        r.PublishedAtUtc);
}
