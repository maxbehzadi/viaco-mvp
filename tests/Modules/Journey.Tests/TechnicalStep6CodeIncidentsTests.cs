using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Viaco.Modules.Journey.Application.Progress;
using Viaco.Modules.Journey.Application.Technical;
using Viaco.Modules.Journey.Infrastructure;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Tests;

public sealed class TechnicalStep6CodeIncidentsTests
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
    public async Task GetStep6Details_ThrowsForbiddenWhileStep6Locked()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, userId, ViacoRoles.NewHire, new HashSet<string>(["repo:viaco-web"])));

        await using var db = CreateDb($"step6-lock-{Guid.NewGuid()}", tenantCtx);
        var knowledgeStore = Substitute.For<IPublishedKnowledgeReadStore>();
        var handler = new GetStep6TechnicalIntroQueryHandler(db, tenantCtx, new RbacAclPolicyGuard(), knowledgeStore);

        await handler.Invoking(h => h.HandleAsync())
            .Should().ThrowAsync<ForbiddenAccessException>()
            .WithMessage("*step-6-technical*");
    }

    [Fact]
    public async Task GetStep6Details_ReturnsHierarchyFiltersCodeRefsByAclAndPreservesCodeIdentifiers()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        // User has repo:viaco-web ONLY (not repo:viaco-core)
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, userId, ViacoRoles.NewHire, new HashSet<string>(["onboarding:general", "repo:viaco-web"])));

        await using var db = CreateDb($"step6-acl-{Guid.NewGuid()}", tenantCtx);
        await using var outboxDb = CreateOutboxDb($"step6-outbox-{Guid.NewGuid()}");
        var guard = new RbacAclPolicyGuard();
        var completeHandler = new CompleteJourneyStepHandler(db, tenantCtx, guard, new EfCoreOutboxPublisher(outboxDb), outboxDb);

        foreach (var stepKey in new[] { "step-1-company", "step-2-products", "step-3-partners", "step-4-culture", "step-5-team-org" })
        {
            await completeHandler.HandleAsync(stepKey);
        }

        var revId = Guid.NewGuid();
        var knowledgeStore = Substitute.For<IPublishedKnowledgeReadStore>();
        knowledgeStore.GetPublishedRevisionsAsync(tenantId, Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns([
                new KnowledgeRevisionDto(
                    revId, tenantId, Guid.NewGuid(), 1, "Checkout Retry Timeout",
                    "Checkout retry deadlock", "Missing lock timeout", "Add SET LOCAL lock_timeout",
                    "prod-viaco-platform", "feat-checkout", ["onboarding:general"], ["step-6-technical"],
                    Guid.NewGuid(), Guid.NewGuid(), "PUBLISHED", null, "capture://99", "L12-L34", DateTimeOffset.UtcNow)
            ]);

        var handler = new GetStep6TechnicalIntroQueryHandler(db, tenantCtx, guard, knowledgeStore);
        var details = await handler.HandleAsync();

        details.Product.Should().Be("VIACO Platform");
        details.Component.Should().NotBeNullOrWhiteSpace();
        details.Feature.Should().NotBeNullOrWhiteSpace();
        details.Dependencies.Should().NotBeEmpty();
        details.HistoricalBugs.Should().ContainSingle(b => b.RevisionId == revId && b.Title == "Checkout Retry Timeout");

        // Must only include repo:viaco-web references and NEVER leak repo:viaco-core references
        details.CodeReferences.Should().NotBeEmpty();
        details.CodeReferences.Should().OnlyContain(c => c.RequiredAclGroup == "repo:viaco-web");
        details.CodeReferences.Should().AllSatisfy(c =>
        {
            c.FilePath.Should().NotBeNullOrWhiteSpace();
            c.CommitSha.Should().NotBeNullOrWhiteSpace();
            c.EndLine.Should().BeGreaterThanOrEqualTo(c.StartLine);
            c.CodeSnippet.Should().NotBeNullOrWhiteSpace();
        });

        details.SafeFirstTask.Title.Should().NotBeNullOrWhiteSpace();
        details.SafeFirstTask.VerificationCommand.Should().NotBeNullOrWhiteSpace();
    }
}
