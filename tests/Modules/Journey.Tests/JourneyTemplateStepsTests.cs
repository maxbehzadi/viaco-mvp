using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Domain;
using Viaco.Modules.Journey.Infrastructure;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Tests;

public sealed class JourneyTemplateStepsTests
{
    private static JourneyDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<JourneyDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new JourneyDbContext(options, tenantCtx);
    }

    [Fact]
    public async Task CreateDefaultTemplate_DefinesAllSevenCanonicalStepsInOrderAndIsolatesTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb($"journey-tpl-{Guid.NewGuid()}", tenantCtx);
        var handler = new CreateDefaultJourneyTemplateHandler(db, tenantCtx, new RbacAclPolicyGuard());

        var template = await handler.HandleAsync("engineering-onboarding");

        template.VersionNo.Should().Be(1);
        template.Steps.Should().HaveCount(7);
        template.Steps.OrderBy(s => s.OrderIndex).Select(s => s.Title).Should().ContainInOrder(
            "Über VIACO",
            "Produkte",
            "Partner",
            "Unternehmenskultur",
            "Team & Organisation",
            "Technische Einführung",
            "Abschluss");

        tenantCtx.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));
        (await db.JourneyTemplates.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task BindStepToRevision_RejectsUnpublishedOrCrossTenantRevisions_AllowsPublishedRevision()
    {
        var tenantA = Guid.NewGuid();
        var revPublished = Guid.NewGuid();
        var revDraft = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        await using var db = CreateDb($"journey-bind-{Guid.NewGuid()}", tenantCtx);
        var tplHandler = new CreateDefaultJourneyTemplateHandler(db, tenantCtx, new RbacAclPolicyGuard());
        var template = await tplHandler.HandleAsync("engineering-onboarding");
        var step6 = template.Steps.Single(s => s.StepKey == "step-6-technical");

        var knowledgeStore = Substitute.For<IPublishedKnowledgeReadStore>();
        knowledgeStore.GetRevisionAsync(tenantA, revDraft, Arg.Any<CancellationToken>())
            .Returns(new KnowledgeRevisionDto(
                revDraft, tenantA, Guid.NewGuid(), 1, "Unapproved Draft", "P", null, "S",
                "prod-viaco-platform", "feat", ["team:platform"], ["step-6-technical"],
                Guid.NewGuid(), Guid.Empty, "DRAFT", null, "capture://1", "L1-L5", DateTimeOffset.UtcNow));

        knowledgeStore.GetRevisionAsync(tenantA, revPublished, Arg.Any<CancellationToken>())
            .Returns(new KnowledgeRevisionDto(
                revPublished, tenantA, Guid.NewGuid(), 1, "Approved Fix", "P", "RC", "S",
                "prod-viaco-platform", "feat", ["team:platform"], ["step-6-technical"],
                Guid.NewGuid(), Guid.NewGuid(), "PUBLISHED", null, "capture://2", "L1-L10", DateTimeOffset.UtcNow));

        var bindHandler = new BindStepToRevisionHandler(db, tenantCtx, new RbacAclPolicyGuard(), knowledgeStore);

        await bindHandler.Invoking(h => h.HandleAsync(step6.Id, revDraft))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*PUBLISHED*");

        var binding = await bindHandler.HandleAsync(step6.Id, revPublished);
        binding.KnowledgeRevisionId.Should().Be(revPublished);
        binding.TenantId.Should().Be(tenantA);
    }
}
