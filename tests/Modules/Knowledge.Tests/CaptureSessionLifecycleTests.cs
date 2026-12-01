using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class CaptureSessionLifecycleTests
{
    private static KnowledgeDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new KnowledgeDbContext(options, tenantCtx);
    }

    [Fact]
    public async Task CreateCapture_IsIdempotentPerTenantAndStartsInDraftWithoutOutboxPublishing()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, userId, ViacoRoles.Engineer, new HashSet<string>(["team:platform"])));

        await using var db = CreateDb($"knowledge-cap-{Guid.NewGuid()}", tenantCtx);
        var outboxOptions = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase($"knowledge-outbox-{Guid.NewGuid()}")
            .Options;
        await using var outboxDb = new OutboxDbContext(outboxOptions);

        var handler = new CreateCaptureSessionHandler(db, tenantCtx, new RbacAclPolicyGuard());
        var request = new CreateCaptureRequest(
            Channel: CaptureChannel.Text,
            RawText: "Redis timeout on checkout solved by increasing pool size.",
            IdempotencyKey: "cap-key-001",
            ProductKey: "prod-viaco-platform");

        var first = await handler.HandleAsync(request);
        var second = await handler.HandleAsync(request);

        first.CaptureId.Should().Be(second.CaptureId);
        first.ProposalId.Should().Be(second.ProposalId);
        first.State.Should().Be(KnowledgeLifecycleState.DRAFT);

        (await db.CaptureSessions.CountAsync()).Should().Be(1);
        (await db.KnowledgeProposals.CountAsync()).Should().Be(1);
        (await outboxDb.OutboxEvents.CountAsync(e => e.EventType == "KnowledgeRevisionPublished")).Should().Be(0);
    }

    [Fact]
    public void KnowledgeProposal_EnforcesCanonicalLifecycleTransitions()
    {
        var proposal = new KnowledgeProposal(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Problem summary",
            "prod-viaco-platform",
            "feat-auth",
            ["team:platform"]);

        proposal.State.Should().Be(KnowledgeLifecycleState.DRAFT);

        // Skipping states directly to PUBLISHED is forbidden
        proposal.Invoking(p => p.TransitionTo(KnowledgeLifecycleState.PUBLISHED))
            .Should().Throw<InvalidOperationException>();

        proposal.TransitionTo(KnowledgeLifecycleState.SUBMITTED);
        proposal.Invoking(p => p.TransitionTo(KnowledgeLifecycleState.PUBLISHED))
            .Should().Throw<InvalidOperationException>();

        proposal.TransitionTo(KnowledgeLifecycleState.TRIAGED);
        proposal.TransitionTo(KnowledgeLifecycleState.IN_REVIEW);
        proposal.TransitionTo(KnowledgeLifecycleState.APPROVED);
        proposal.TransitionTo(KnowledgeLifecycleState.PUBLISHED);
        proposal.State.Should().Be(KnowledgeLifecycleState.PUBLISHED);
    }

    [Fact]
    public async Task KnowledgeDbContext_EnforcesGlobalTenantIsolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = $"knowledge-iso-{Guid.NewGuid()}";
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.Engineer, new HashSet<string>(["all"])));

        await using var db = CreateDb(dbName, tenantCtx);
        var handler = new CreateCaptureSessionHandler(db, tenantCtx, new RbacAclPolicyGuard());
        var created = await handler.HandleAsync(new CreateCaptureRequest(CaptureChannel.Text, "Tenant A capture", "k-a"));

        tenantCtx.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.Engineer, new HashSet<string>(["all"])));
        (await db.CaptureSessions.CountAsync()).Should().Be(0);
        (await db.CaptureSessions.FirstOrDefaultAsync(c => c.Id == created.CaptureId)).Should().BeNull();
    }
}
