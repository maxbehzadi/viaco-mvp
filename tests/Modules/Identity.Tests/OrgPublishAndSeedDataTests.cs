using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Application.Org;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Modules.Identity.Infrastructure;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Tests;

public sealed class OrgPublishAndSeedDataTests
{
    private static IdentityDbContext CreateIdentityDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new IdentityDbContext(options, tenantCtx);
    }

    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    [Fact]
    public async Task PublishOrgImport_AppliesEntitiesEmitsOutboxEventAndRejectsCyclesOrRepublish()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateIdentityDb($"org-pub-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"org-outbox-{Guid.NewGuid()}");
        var outboxPublisher = new EfCoreOutboxPublisher(outboxDb);
        var guard = new RbacAclPolicyGuard();
        var validator = new OrgRelationGraphValidator();

        var stageHandler = new StageOrgImportCommandHandler(db, tenantCtx, guard);
        var diffHandler = new GetOrgImportDiffQueryHandler(db, tenantCtx, guard, validator);
        var publishHandler = new PublishOrgImportCommandHandler(
            db, tenantCtx, guard, validator, diffHandler, outboxPublisher, outboxDb);

        // 1. Cyclic batch must be rejected at publish
        var cyclicBatch = await stageHandler.HandleAsync(new StageOrgImportRequest(
            "bad-hr",
            [
                new StagedOrgEntityDto("Person", "p-1", "Alice", Email: "a@v.local", Role: "Engineer"),
                new StagedOrgEntityDto("Person", "p-2", "Bob", Email: "b@v.local", Role: "Engineer")
            ],
            [
                new StagedOrgRelationDto("REPORTS_TO", "p-1", "p-2"),
                new StagedOrgRelationDto("REPORTS_TO", "p-2", "p-1")
            ]));

        await publishHandler.Invoking(h => h.HandleAsync(cyclicBatch.Id))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*validation*");

        // 2. Valid batch publishes atomically & emits OrgSeedPublished
        var validBatch = await stageHandler.HandleAsync(new StageOrgImportRequest(
            "hr-sync",
            [
                new StagedOrgEntityDto("Organization", "org-viaco", "VIACO GmbH"),
                new StagedOrgEntityDto("Department", "dept-eng", "Engineering", ParentExternalKey: "org-viaco"),
                new StagedOrgEntityDto("Team", "team-core", "Platform Core", ParentExternalKey: "dept-eng"),
                new StagedOrgEntityDto("Person", "person-mg", "Michael Gruber", Email: "mg@viaco.local", Role: ViacoRoles.PeopleManager, Location: "Wien")
            ],
            [
                new StagedOrgRelationDto("MANAGES", "person-mg", "team-core", ValidFromUtc: null, ValidToUtc: null)
            ]));

        var result = await publishHandler.HandleAsync(validBatch.Id);
        result.Should().NotBeNull();
        result!.PublishedBatchId.Should().Be(validBatch.Id);
        result.AppliedEntities.Should().Be(4);
        result.AppliedRelations.Should().Be(1);

        (await db.Organizations.CountAsync()).Should().Be(1);
        (await db.Teams.CountAsync()).Should().Be(1);
        (await db.People.CountAsync()).Should().Be(1);
        (await db.OrgRelations.CountAsync()).Should().Be(1);

        var outboxMsg = await outboxDb.OutboxEvents.SingleAsync();
        outboxMsg.EventType.Should().Be("OrgSeedPublished");
        outboxMsg.TenantId.Should().Be(tenantId);

        // 3. Re-publishing already published batch throws conflict
        await publishHandler.Invoking(h => h.HandleAsync(validBatch.Id))
            .Should().ThrowAsync<OrgBatchAlreadyPublishedException>();
    }

    [Fact]
    public async Task ViacoDemoOrgSeeder_SeedsRealisticViacoDataWithNullUnknownDatesAndOutboxEvent()
    {
        var tenantId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateIdentityDb($"org-seed-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"org-seed-outbox-{Guid.NewGuid()}");
        var outboxPublisher = new EfCoreOutboxPublisher(outboxDb);
        var seeder = new ViacoDemoOrgSeeder(db, tenantCtx, new RbacAclPolicyGuard(), outboxPublisher, outboxDb);

        var summary = await seeder.SeedDemoAsync();

        summary.TenantId.Should().Be(tenantId);
        summary.PeopleCount.Should().BeGreaterThanOrEqualTo(3);

        var people = await db.People.ToListAsync();
        people.Select(p => p.Name).Should().Contain(["Michael Gruber", "Alex Gruber", "Max Behzadi"]);

        // Unknown historical dates must remain null rather than unverified mock dates treated as fact
        var relations = await db.OrgRelations.ToListAsync();
        relations.Should().NotBeEmpty();
        relations.Should().OnlyContain(r => r.ValidFromUtc == null);

        (await outboxDb.OutboxEvents.CountAsync(e => e.EventType == "OrgSeedPublished")).Should().Be(1);
    }
}
