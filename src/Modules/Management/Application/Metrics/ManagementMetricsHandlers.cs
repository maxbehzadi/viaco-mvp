using Viaco.Shared.Journey;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Application.Metrics;

public sealed record ManagementMetricsDto(
    int Aktiv,
    int DieseWoche,
    decimal Abschlussquote,
    int TotalOnboardings,
    DateTimeOffset ComputedAtUtc);

public sealed class GetManagementMetricsQueryHandler(
    IProgressEventReadStore progressReadStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<ManagementMetricsDto> HandleAsync(
        DateTimeOffset? referenceUtc = null,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var now = referenceUtc ?? DateTimeOffset.UtcNow;
        var weekAgo = now.AddDays(-7);

        var assignments = await progressReadStore.GetAssignmentsAsync(tenantContext.TenantId, cancellationToken);
        var events = await progressReadStore.GetProgressEventsAsync(tenantContext.TenantId, cancellationToken);

        var eventsByAssignment = events
            .Where(e => string.Equals(e.EventType, "STEP_COMPLETED", StringComparison.OrdinalIgnoreCase))
            .GroupBy(e => e.AssignmentId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.StepKey).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var completedAssignments = 0;
        var activeAssignments = 0;

        foreach (var assignment in assignments)
        {
            var completedCount = eventsByAssignment.GetValueOrDefault(assignment.AssignmentId, 0);

            if (completedCount >= assignment.TotalSteps && assignment.TotalSteps > 0)
            {
                completedAssignments++;
            }
            else
            {
                activeAssignments++;
            }
        }

        var eventsThisWeek = events.Count(e =>
            string.Equals(e.EventType, "STEP_COMPLETED", StringComparison.OrdinalIgnoreCase) &&
            e.OccurredAtUtc >= weekAgo &&
            e.OccurredAtUtc <= now);

        var completionRate = assignments.Count == 0
            ? 0.0m
            : Math.Round((decimal)completedAssignments / assignments.Count * 100.0m, 1);

        return new ManagementMetricsDto(
            Aktiv: activeAssignments,
            DieseWoche: eventsThisWeek,
            Abschlussquote: completionRate,
            TotalOnboardings: assignments.Count,
            ComputedAtUtc: now);
    }
}
