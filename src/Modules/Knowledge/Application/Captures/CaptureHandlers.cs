using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Application.Captures;

public sealed record CreateCaptureRequest(
    CaptureChannel Channel,
    string RawText,
    string IdempotencyKey,
    string? ProductKey = null,
    string? FeatureKey = null,
    IReadOnlyCollection<string>? AllowedAclGroups = null,
    ProposalRiskLevel RiskLevel = ProposalRiskLevel.Medium);

public sealed record CreateCaptureResult(
    Guid CaptureId,
    Guid ProposalId,
    KnowledgeLifecycleState State,
    bool CreatedNew);

public sealed record CaptureDetailDto(
    Guid CaptureId,
    Guid ProposalId,
    Guid TenantId,
    Guid AuthorUserId,
    CaptureChannel Channel,
    string RawText,
    KnowledgeLifecycleState State,
    string? ProductKey,
    string? FeatureKey,
    DateTimeOffset CreatedAtUtc);

public sealed class CreateCaptureSessionHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<CreateCaptureResult> HandleAsync(
        CreateCaptureRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var existingCapture = await dataStore.CaptureSessions
            .FirstOrDefaultAsync(
                c => c.TenantId == tenantContext.TenantId && c.IdempotencyKey == request.IdempotencyKey.Trim(),
                cancellationToken);

        if (existingCapture is not null)
        {
            var existingProposal = await dataStore.KnowledgeProposals
                .FirstAsync(p => p.CaptureSessionId == existingCapture.Id, cancellationToken);
            return new CreateCaptureResult(existingCapture.Id, existingProposal.Id, existingProposal.State, CreatedNew: false);
        }

        var capture = new CaptureSession(
            Guid.NewGuid(),
            tenantContext.TenantId,
            tenantContext.UserId,
            request.Channel,
            request.RawText,
            request.IdempotencyKey,
            request.ProductKey,
            request.FeatureKey);

        var aclGroups = request.AllowedAclGroups is { Count: > 0 }
            ? request.AllowedAclGroups
            : tenantContext.AclGroups.ToArray();

        var summaryTitle = request.RawText.Length > 80
            ? request.RawText[..80]
            : request.RawText;

        var proposal = new KnowledgeProposal(
            Guid.NewGuid(),
            tenantContext.TenantId,
            capture.Id,
            tenantContext.UserId,
            summaryTitle,
            request.ProductKey ?? "prod-viaco-platform",
            request.FeatureKey ?? "general",
            aclGroups,
            request.RiskLevel);

        dataStore.AddEntity(capture);
        dataStore.AddEntity(proposal);
        await dataStore.SaveChangesAsync(cancellationToken);

        return new CreateCaptureResult(capture.Id, proposal.Id, proposal.State, CreatedNew: true);
    }
}

public sealed class GetCaptureSessionQueryHandler(
    IKnowledgeDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<CaptureDetailDto?> HandleAsync(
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
            .FirstOrDefaultAsync(p => p.CaptureSessionId == capture.Id && p.TenantId == tenantContext.TenantId, cancellationToken);

        return new CaptureDetailDto(
            capture.Id,
            proposal?.Id ?? Guid.Empty,
            capture.TenantId,
            capture.AuthorUserId,
            capture.Channel,
            capture.RawText,
            proposal?.State ?? capture.State,
            capture.ProductKey,
            capture.FeatureKey,
            capture.CreatedAtUtc);
    }
}
