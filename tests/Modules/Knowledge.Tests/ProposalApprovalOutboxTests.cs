using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Application.Extraction;
using Viaco.Modules.Knowledge.Application.Review;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class ProposalApprovalOutboxTests
{
    private static KnowledgeDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new KnowledgeDbContext(options, tenantCtx);
    }

    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    private static async Task<(Guid CaptureId, Guid ProposalId)> SeedTriagedProposalAsync(
        KnowledgeDbContext db,
        MutableTenantContext tenantCtx,
        Guid tenantId,
        Guid authorId,
        string problem,
        string solution,
        ProposalRiskLevel riskLevel,
        string idemKey)
    {
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, authorId, ViacoRoles.Engineer, new HashSet<string>(["team:platform", "sme:review"])));
        var guard = new RbacAclPolicyGuard();
        var create = new CreateCaptureSessionHandler(db, tenantCtx, guard);
        var created = await create.HandleAsync(new CreateCaptureRequest(
            CaptureChannel.Text,
            $"Problem: {problem} Ursache: Pool saturation Lösung: {solution}",
            idemKey,
            "prod-viaco-platform",
            "feat-checkout",
            ["team:platform"],
            riskLevel));

        var proposal = await db.KnowledgeProposals.SingleAsync(p => p.Id == created.ProposalId);
        proposal.TransitionTo(KnowledgeLifecycleState.SUBMITTED);
        await db.SaveChangesAsync();

        var extract = new ExtractCaptureCandidateHandler(db, tenantCtx, guard, new MockKnowledgeExtractionAdapter());
        await extract.HandleAsync(created.CaptureId);

        // Preserve explicit risk level for test determinism
        proposal.ApplyExtraction(
            problem, "Checkout context", "Pool saturation", solution,
            "prod-viaco-platform", "feat-checkout", 0.91m, riskLevel);
        await db.SaveChangesAsync();

        return (created.CaptureId, created.ProposalId);
    }

    [Fact]
    public async Task ApproveHighRiskProposal_BlocksSelfApproval_AllowsDistinctReviewer()
    {
        var tenantId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();

        await using var db = CreateDb($"approval-self-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"approval-outbox-{Guid.NewGuid()}");
        var outboxPub = new EfCoreOutboxPublisher(outboxDb);

        var (_, proposalId) = await SeedTriagedProposalAsync(
            db, tenantCtx, tenantId, authorId,
            "Postgres deadlock on checkout", "Use advisory lock ordering",
            ProposalRiskLevel.High, "k-high-1");

        var approveHandler = new ApproveKnowledgeProposalHandler(
            db, tenantCtx, new RbacAclPolicyGuard(), outboxPub, outboxDb);

        // Author trying to self-approve High risk proposal -> ForbiddenAccessException
        await approveHandler.Invoking(h => h.HandleAsync(proposalId, new ApproveProposalRequest()))
            .Should().ThrowAsync<ForbiddenAccessException>()
            .WithMessage("*self-approval*");

        // Distinct SME/Manager reviewer succeeds
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, reviewerId, ViacoRoles.PeopleManager, new HashSet<string>(["team:platform", "sme:review"])));
        var result = await approveHandler.HandleAsync(proposalId, new ApproveProposalRequest(["step-6-technical"]));

        result.Should().NotBeNull();
        result!.Status.Should().Be("PUBLISHED");
        result.RevisionNo.Should().Be(1);

        var outboxMsg = await outboxDb.OutboxEvents.SingleAsync(e => e.EventType == "KnowledgeRevisionPublished");
        outboxMsg.TenantId.Should().Be(tenantId);
    }

    [Fact]
    public async Task ApproveProposal_DetectsConflictAndMarksNeedsReconciliation_UnlessExplicitlySuperseding()
    {
        var tenantId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();

        await using var db = CreateDb($"approval-conflict-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"conflict-outbox-{Guid.NewGuid()}");
        var outboxPub = new EfCoreOutboxPublisher(outboxDb);
        var approveHandler = new ApproveKnowledgeProposalHandler(
            db, tenantCtx, new RbacAclPolicyGuard(), outboxPub, outboxDb);

        var (_, p1Id) = await SeedTriagedProposalAsync(
            db, tenantCtx, tenantId, authorId,
            "Redis checkout timeout", "Set pool size to 32",
            ProposalRiskLevel.Medium, "k-conf-1");

        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, reviewerId, ViacoRoles.PeopleManager, new HashSet<string>(["team:platform", "sme:review"])));
        var rev1 = await approveHandler.HandleAsync(p1Id, new ApproveProposalRequest(["step-6-technical"]));
        rev1!.RevisionNo.Should().Be(1);

        // Second proposal for same problem with conflicting solution without SupersedesRevisionId -> NEEDS_RECONCILIATION
        var (_, p2Id) = await SeedTriagedProposalAsync(
            db, tenantCtx, tenantId, authorId,
            "Redis checkout timeout", "Set pool size to 128 and enable pipelining",
            ProposalRiskLevel.Medium, "k-conf-2");

        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, reviewerId, ViacoRoles.PeopleManager, new HashSet<string>(["team:platform", "sme:review"])));
        var conflictResult = await approveHandler.HandleAsync(p2Id, new ApproveProposalRequest(["step-6-technical"]));

        conflictResult!.Status.Should().Be("NEEDS_RECONCILIATION");
        (await db.KnowledgeRevisions.CountAsync()).Should().Be(1);

        // Now approve explicitly superseding rev1 -> creates revision_no 2 and marks rev1 SUPERSEDED
        var rev2 = await approveHandler.HandleAsync(p2Id, new ApproveProposalRequest(["step-6-technical"], SupersedesRevisionId: rev1.RevisionId));
        rev2!.Status.Should().Be("PUBLISHED");
        rev2.RevisionNo.Should().Be(2);

        var oldRevision = await db.KnowledgeRevisions.SingleAsync(r => r.Id == rev1.RevisionId);
        oldRevision.Status.Should().Be("SUPERSEDED");
    }
}
