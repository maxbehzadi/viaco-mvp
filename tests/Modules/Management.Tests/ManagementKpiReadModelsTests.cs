using FluentAssertions;
using NSubstitute;
using Viaco.Modules.Management.Application.Metrics;
using Viaco.Shared.Journey;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Tests;

public sealed class ManagementKpiReadModelsTests
{
    [Fact]
    public async Task GetMetrics_DerivesAktivDieseWocheAndAbschlussquoteStrictlyFromProgressEvents()
    {
        var tenantId = Guid.NewGuid();
        var assign1 = Guid.NewGuid();
        var assign2 = Guid.NewGuid();
        var emp1 = Guid.NewGuid();
        var emp2 = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantId, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["management:hub"])));

        var readStore = Substitute.For<IProgressEventReadStore>();
        readStore.GetAssignmentsAsync(tenantId, Arg.Any<CancellationToken>())
            .Returns([
                new JourneyAssignmentSummaryDto(assign1, tenantId, emp1, "Max Behzadi", "engineering-onboarding", "team-platform",
                    Guid.NewGuid(), "Alex Gruber", "Wien", 1, now.AddDays(-10),
                    ["step-1-company", "step-2-products", "step-3-partners", "step-4-culture"], 7),
                new JourneyAssignmentSummaryDto(assign2, tenantId, emp2, "Laura Klein", "engineering-onboarding", "team-platform",
                    Guid.NewGuid(), "Alex Gruber", "Wien", 1, now.AddDays(-20),
                    ["step-1-company", "step-2-products", "step-3-partners", "step-4-culture", "step-5-team-org", "step-6-technical", "step-7-handoff"], 7)
            ]);

        readStore.GetProgressEventsAsync(tenantId, Arg.Any<CancellationToken>())
            .Returns([
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign1, emp1, "step-1-company", 1, "STEP_COMPLETED", now.AddDays(-10)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign1, emp1, "step-2-products", 2, "STEP_COMPLETED", now.AddDays(-9)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign1, emp1, "step-3-partners", 3, "STEP_COMPLETED", now.AddDays(-8)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign1, emp1, "step-4-culture", 4, "STEP_COMPLETED", now.AddDays(-1)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-1-company", 1, "STEP_COMPLETED", now.AddDays(-20)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-2-products", 2, "STEP_COMPLETED", now.AddDays(-19)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-3-partners", 3, "STEP_COMPLETED", now.AddDays(-18)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-4-culture", 4, "STEP_COMPLETED", now.AddDays(-17)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-5-team-org", 5, "STEP_COMPLETED", now.AddDays(-16)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-6-technical", 6, "STEP_COMPLETED", now.AddDays(-15)),
                new ProgressEventDto(Guid.NewGuid(), tenantId, assign2, emp2, "step-7-handoff", 7, "STEP_COMPLETED", now.AddDays(-2))
            ]);

        var handler = new GetManagementMetricsQueryHandler(readStore, tenantCtx, new RbacAclPolicyGuard());
        var metrics = await handler.HandleAsync(now);

        metrics.Aktiv.Should().Be(1); // assign1 has 4/7 completed (<7), assign2 is 7/7 completed
        metrics.DieseWoche.Should().Be(2); // 2 events occurred within the last 7 days
        metrics.Abschlussquote.Should().Be(50.0m); // 1 of 2 completed -> 50%

        // Ensure zero forbidden HR motivation/hiring scoring fields exist on DTO
        var propNames = typeof(ManagementMetricsDto).GetProperties().Select(p => p.Name).ToArray();
        propNames.Should().NotContain(n =>
            n.Contains("Motivation", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Hiring", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetMetrics_DeniesNonManagerRoles()
    {
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, Guid.NewGuid(), Guid.NewGuid(), ViacoRoles.NewHire, new HashSet<string>(["onboarding:general"])));

        var readStore = Substitute.For<IProgressEventReadStore>();
        var handler = new GetManagementMetricsQueryHandler(readStore, tenantCtx, new RbacAclPolicyGuard());

        await handler.Invoking(h => h.HandleAsync())
            .Should().ThrowAsync<ForbiddenAccessException>();
    }
}
