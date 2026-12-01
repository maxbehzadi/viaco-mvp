using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Modules.Identity.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Tests;

public sealed class OrgEntitiesRelationsTests
{
    private static IdentityDbContext CreateDb(string dbName, MutableTenantContext tenantContext)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new IdentityDbContext(options, tenantContext);
    }

    [Fact]
    public void OrgRelationGraphValidator_RejectsSelfAndTransitiveCyclesOnActiveReportsToEdges()
    {
        var tenantId = Guid.NewGuid();
        var validator = new OrgRelationGraphValidator();

        var personA = Guid.NewGuid();
        var personB = Guid.NewGuid();
        var personC = Guid.NewGuid();

        var selfLoop = new OrgRelation(
            Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO,
            personA, personA, validFromUtc: null, validToUtc: null, evidenceSource: "seed");

        validator.Invoking(v => v.ValidateAcyclicReportsTo([], selfLoop))
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*cycle*");

        var existingEdges = new[]
        {
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, personA, personB, null, null, "seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, personB, personC, null, null, "seed")
        };

        var closingCycleEdge = new OrgRelation(
            Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, personC, personA, null, null, "seed");

        validator.Invoking(v => v.ValidateAcyclicReportsTo(existingEdges, closingCycleEdge))
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*cycle*");

        // Closed historical edge should NOT trigger an active cycle
        var closedHistorical = new OrgRelation(
            Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, personC, personA,
            validFromUtc: DateTimeOffset.UtcNow.AddYears(-2),
            validToUtc: DateTimeOffset.UtcNow.AddYears(-1),
            evidenceSource: "history");
        validator.ValidateAcyclicReportsTo(existingEdges, closedHistorical);
    }

    [Fact]
    public void OrgEntitiesAndTemporalRelations_ArePersistedAndStrictlyTenantIsolated()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = $"org-entities-{Guid.NewGuid()}";
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["all"])));

        using (var db = CreateDb(dbName, tenantCtx))
        {
            var org = new Organization(Guid.NewGuid(), tenantA, "org-viaco", "VIACO GmbH");
            var dept = new Department(Guid.NewGuid(), tenantA, "dept-eng", "Engineering", org.Id);
            var team = new Team(Guid.NewGuid(), tenantA, "team-platform", "Platform Core", dept.Id);
            var product = new Product(Guid.NewGuid(), tenantA, "prod-hub", "VIACO Platform");
            var partner = new Partner(Guid.NewGuid(), tenantA, "partner-cloud", "EU Sovereign Cloud");
            var manager = new Person(Guid.NewGuid(), tenantA, "person-mg", "Michael Gruber", "michael.gruber@viaco.local", "PeopleManager", "Wien");
            var engineer = new Person(Guid.NewGuid(), tenantA, "person-ag", "Alex Gruber", "alex.gruber@viaco.local", "Engineer", "Wien");
            var membership = new OrgMembership(Guid.NewGuid(), tenantA, engineer.Id, team.Id, "Senior Engineer", null, null);
            var relation = new OrgRelation(Guid.NewGuid(), tenantA, OrgRelationType.MANAGES, manager.Id, team.Id, null, null, "org-seed");
            var ownsRelation = new OrgRelation(Guid.NewGuid(), tenantA, OrgRelationType.OWNS, team.Id, product.Id, null, null, "org-seed");

            db.Organizations.Add(org);
            db.Departments.Add(dept);
            db.Teams.Add(team);
            db.Products.Add(product);
            db.Partners.Add(partner);
            db.People.AddRange(manager, engineer);
            db.OrgMemberships.Add(membership);
            db.OrgRelations.AddRange(relation, ownsRelation);

            // Seed Tenant B organization
            db.Organizations.Add(new Organization(Guid.NewGuid(), tenantB, "org-other", "Other Corp"));
            db.SaveChanges();
        }

        using var readDb = CreateDb(dbName, tenantCtx);
        readDb.Organizations.Should().ContainSingle(o => o.ExternalKey == "org-viaco");
        readDb.Departments.Should().ContainSingle();
        readDb.Teams.Should().ContainSingle();
        readDb.Products.Should().ContainSingle();
        readDb.Partners.Should().ContainSingle();
        readDb.People.Should().HaveCount(2);
        readDb.OrgMemberships.Should().ContainSingle();
        readDb.OrgRelations.Should().HaveCount(2);

        tenantCtx.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["all"])));
        readDb.Organizations.Should().ContainSingle(o => o.ExternalKey == "org-other");
        readDb.People.Should().BeEmpty();
        readDb.OrgRelations.Should().BeEmpty();
    }

    [Fact]
    public void OrgRelationTypeParser_RejectsUnsupportedRelationshipType()
    {
        var act = () => OrgRelationTypeParser.ParseStrict("FRIEND_OF");
        act.Should().Throw<ArgumentException>();
    }
}
