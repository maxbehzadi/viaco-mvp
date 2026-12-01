using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Application.Org;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Modules.Identity.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Tests;

public sealed class OrgImportStagingDiffTests
{
    private static IdentityDbContext CreateDb(string dbName, MutableTenantContext tenantContext)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new IdentityDbContext(options, tenantContext);
    }

    [Fact]
    public async Task Diff_MatchesStrictlyOnTenantAndExternalKey_NeverAutoMergingByName()
    {
        var tenantA = Guid.NewGuid();
        var dbName = $"org-diff-{Guid.NewGuid()}";
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb(dbName, tenantCtx);
        db.Teams.Add(new Team(Guid.NewGuid(), tenantA, "team-core-1", "Core Platform"));
        db.Teams.Add(new Team(Guid.NewGuid(), tenantA, "team-payments", "Payments"));
        await db.SaveChangesAsync();

        var stageHandler = new StageOrgImportCommandHandler(db, tenantCtx, new RbacAclPolicyGuard());
        var diffHandler = new GetOrgImportDiffQueryHandler(db, tenantCtx, new RbacAclPolicyGuard(), new OrgRelationGraphValidator());

        var batch = await stageHandler.HandleAsync(new StageOrgImportRequest(
            SourceName: "hr-sync",
            Entities:
            [
                // Same Name "Core Platform" as team-core-1, DIFFERENT ExternalKey -> must be ADDED, never auto-merged!
                new StagedOrgEntityDto("Team", "team-core-2", "Core Platform"),
                // Same ExternalKey as team-core-1, unchanged Name -> UNCHANGED
                new StagedOrgEntityDto("Team", "team-core-1", "Core Platform"),
                // Same ExternalKey as team-payments, new Name -> UPDATED
                new StagedOrgEntityDto("Team", "team-payments", "Payments & Billing")
            ],
            Relations:
            [
                new StagedOrgRelationDto("REPORTS_TO", "person-a", "person-b", null, null),
                new StagedOrgRelationDto("REPORTS_TO", "person-b", "person-a", null, null)
            ]));

        // Staging must NOT mutate live canonical tables
        (await db.Teams.CountAsync()).Should().Be(2);

        var diff = await diffHandler.HandleAsync(batch.Id);
        diff.Should().NotBeNull();
        diff!.Added.Should().ContainSingle(x => x.ExternalKey == "team-core-2" && x.Name == "Core Platform");
        diff.Unchanged.Should().ContainSingle(x => x.ExternalKey == "team-core-1");
        diff.Updated.Should().ContainSingle(x => x.ExternalKey == "team-payments" && x.Name == "Payments & Billing");
        diff.ValidationErrors.Should().ContainSingle(err => err.Contains("cycle", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Diff_EnforcesCrossTenantIsolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = $"org-diff-iso-{Guid.NewGuid()}";
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb(dbName, tenantCtx);
        var stageHandler = new StageOrgImportCommandHandler(db, tenantCtx, new RbacAclPolicyGuard());
        var batch = await stageHandler.HandleAsync(new StageOrgImportRequest(
            "hr-sync",
            [new StagedOrgEntityDto("Organization", "org-a", "Tenant A Org")],
            []));

        tenantCtx.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));
        var diffHandler = new GetOrgImportDiffQueryHandler(db, tenantCtx, new RbacAclPolicyGuard(), new OrgRelationGraphValidator());
        var diff = await diffHandler.HandleAsync(batch.Id);

        diff.Should().BeNull();
    }
}
