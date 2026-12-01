using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Journey.Application.Progress;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Domain;
using Viaco.Modules.Journey.Infrastructure;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Tests;

public sealed class AssignmentProgressIdempotencyTests
{
    private static JourneyDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<JourneyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new JourneyDbContext(options, tenantCtx);
    }

    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    [Fact]
    public async Task AssignJourney_PinsTemplateVersionAndRejectsOutOfOrderCompletion()
    {
        var tenantId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, managerId, ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb($"journey-assign-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"journey-outbox-{Guid.NewGuid()}");
        var guard = new RbacAclPolicyGuard();
        var tplHandler = new CreateDefaultJourneyTemplateHandler(db, tenantCtx, guard);
        var v1 = await tplHandler.HandleAsync("engineering-onboarding");

        var assignHandler = new AssignJourneyHandler(db, tenantCtx, guard, new EfCoreOutboxPublisher(outboxDb), outboxDb);
        var assignment = await assignHandler.HandleAsync(new AssignJourneyRequest(
            EmployeeUserId: employeeId,
            EmployeeName: "Max Behzadi",
            RoleKey: "engineering-onboarding",
            TeamKey: "team-platform",
            MentorUserId: Guid.NewGuid(),
            MentorName: "Alex Gruber",
            Location: "Wien"));

        assignment.PinnedTemplateVersionNo.Should().Be(1);
        assignment.TemplateId.Should().Be(v1.Id);

        // Publishing template v2 must NOT mutate pinned assignment version
        var v2 = await tplHandler.HandleAsync("engineering-onboarding");
        v2.VersionNo.Should().Be(2);
        var reloaded = await db.JourneyAssignments.SingleAsync(a => a.Id == assignment.Id);
        reloaded.PinnedTemplateVersionNo.Should().Be(1);

        // Switch context to employee and attempt Step 2 before Step 1
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, employeeId, ViacoRoles.NewHire, new HashSet<string>(["onboarding:general"])));
        var completeHandler = new CompleteJourneyStepHandler(db, tenantCtx, guard, new EfCoreOutboxPublisher(outboxDb), outboxDb);

        await completeHandler.Invoking(h => h.HandleAsync("step-2-products"))
            .Should().ThrowAsync<PrerequisiteNotMetException>();
    }

    [Fact]
    public async Task CompleteStep_IsIdempotentViaAppendOnlyProgressEventsAndHidesLockedFutureContent()
    {
        var tenantId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, managerId, ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb($"journey-idem-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"journey-idem-outbox-{Guid.NewGuid()}");
        var guard = new RbacAclPolicyGuard();

        var assignHandler = new AssignJourneyHandler(db, tenantCtx, guard, new EfCoreOutboxPublisher(outboxDb), outboxDb);
        await assignHandler.HandleAsync(new AssignJourneyRequest(
            employeeId, "Max Behzadi", "engineering-onboarding", "team-platform",
            Guid.NewGuid(), "Alex Gruber", "Wien"));

        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, employeeId, ViacoRoles.NewHire, new HashSet<string>(["onboarding:general"])));
        var getHandler = new GetMyJourneyHandler(db, tenantCtx, guard);
        var initialJourney = await getHandler.HandleAsync();
        initialJourney.Should().NotBeNull();
        initialJourney!.Steps[0].State.Should().Be("Active");
        initialJourney.Steps[0].ContentMarkdown.Should().NotBeNullOrWhiteSpace();
        initialJourney.Steps[2].State.Should().Be("Locked");
        initialJourney.Steps[2].ContentMarkdown.Should().BeNull("locked future steps must not leak content");

        var completeHandler = new CompleteJourneyStepHandler(db, tenantCtx, guard, new EfCoreOutboxPublisher(outboxDb), outboxDb);
        var first = await completeHandler.HandleAsync("step-1-company");
        var second = await completeHandler.HandleAsync("step-1-company");

        first.CompletedCount.Should().Be(1);
        second.CompletedCount.Should().Be(1);
        second.UnlockedNextStepKey.Should().Be("step-2-products");

        // Append-only progress_events must contain exactly 1 STEP_COMPLETED event
        (await db.ProgressEvents.CountAsync(e => e.EventType == "STEP_COMPLETED")).Should().Be(1);
    }
}
