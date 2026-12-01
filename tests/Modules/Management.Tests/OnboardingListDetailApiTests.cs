using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Viaco.Modules.Management.Application.Onboardings;
using Viaco.Modules.Management.Domain;
using Viaco.Modules.Management.Infrastructure;
using Viaco.Shared.Journey;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Tests;

public sealed class OnboardingListDetailApiTests
{
    private static ManagementDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<ManagementDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ManagementDbContext(options, tenantCtx);
    }

    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    [Fact]
    public async Task GetOnboardings_ReturnsSevenStepChecklistAndQualitativeIndicatorsWithoutHrMotivationScoring()
    {
        var tenantId = Guid.NewGuid();
        var assignId = Guid.NewGuid();
        var empId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        var readStore = Substitute.For<IProgressEventReadStore>();
        readStore.GetAssignmentsAsync(tenantId, Arg.Any<CancellationToken>())
            .Returns([
                new JourneyAssignmentSummaryDto(
                    assignId, tenantId, empId, "Max Behzadi", "engineering-onboarding", "team-platform",
                    Guid.NewGuid(), "Alex Gruber", "Wien", 1, now.AddDays(-7),
                    ["step-1-company", "step-2-products", "step-3-partners", "step-4-culture"], 7)
            ]);

        readStore.GetProgressEventsAsync(tenantId, Arg.Any<CancellationToken>())
            .Returns([
                new ProgressEventDto(Guid.NewGuid(), tenantId, assignId, empId, "step-1-company", 1, "STEP_COMPLETED", now.AddDays(-6)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assignId, empId, "step-2-products", 2, "STEP_COMPLETED", now.AddDays(-5)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assignId, empId, "step-3-partners", 3, "STEP_COMPLETED", now.AddDays(-4)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assignId, empId, "step-4-culture", 4, "STEP_COMPLETED", now.AddDays(-1))
            ]);

        await using var db = CreateDb($"mgmt-list-{Guid.NewGuid()}", tenantCtx);
        var handler = new GetManagementOnboardingsQueryHandler(readStore, db, tenantCtx, new RbacAclPolicyGuard());
        var list = await handler.HandleAsync();

        list.Should().ContainSingle();
        var max = list[0];
        max.EmployeeName.Should().Be("Max Behzadi");
        max.CompletedCount.Should().Be(4);
        max.TotalSteps.Should().Be(7);
        max.MentorName.Should().Be("Alex Gruber");
        max.Standort.Should().Be("Wien");
        max.Checklist.Should().HaveCount(7);
        max.Checklist.Count(c => c.Completed).Should().Be(4);
        max.QualitativeIndicators.Should().NotBeEmpty();
    }

    [Fact]
    public async Task AccessGrants_CreateAndRevoke_EnforcesTenantIsolationAndEmitsOutboxRevocation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var targetUser = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb($"mgmt-grants-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"mgmt-grants-outbox-{Guid.NewGuid()}");
        var outboxPub = new EfCoreOutboxPublisher(outboxDb);
        var guard = new RbacAclPolicyGuard();

        var grantHandler = new GrantAccessHandler(db, tenantCtx, guard);
        var revokeHandler = new RevokeAccessHandler(db, tenantCtx, guard, outboxPub, outboxDb);

        var grant = await grantHandler.HandleAsync(new CreateAccessGrantRequest(targetUser, "repo:viaco-core", "Step 6 Repository"));
        grant.IsActive.Should().BeTrue();

        // Tenant B cannot revoke Tenant A's grant
        tenantCtx.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));
        var crossTenantRevoke = await revokeHandler.HandleAsync(grant.Id);
        crossTenantRevoke.Should().BeFalse();

        // Tenant A revokes -> IsActive = false + SourceAccessRevoked outbox event
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));
        var revoked = await revokeHandler.HandleAsync(grant.Id);
        revoked.Should().BeTrue();

        var reloaded = await db.AccessGrants.SingleAsync(g => g.Id == grant.Id);
        reloaded.IsActive.Should().BeFalse();
        reloaded.RevokedAtUtc.Should().NotBeNull();
        (await outboxDb.OutboxEvents.CountAsync(e => e.EventType == "SourceAccessRevoked")).Should().Be(1);
    }
}
