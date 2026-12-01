using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Management.Domain;
using Viaco.Shared.Journey;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Application.Onboardings;

public sealed record ChecklistStepStatusDto(
    int OrderIndex,
    string StepKey,
    string Title,
    bool Completed);

public sealed record QualitativeIndicatorDto(string Label, int Percent);

public sealed record OnboardingEmployeeDetailDto(
    Guid AssignmentId,
    Guid EmployeeUserId,
    string EmployeeName,
    string RoleKey,
    string TeamKey,
    string MentorName,
    string Standort,
    DateTimeOffset JourneyStart,
    int CompletedCount,
    int TotalSteps,
    string Status,
    IReadOnlyList<ChecklistStepStatusDto> Checklist,
    IReadOnlyList<QualitativeIndicatorDto> QualitativeIndicators,
    string[] ActiveAccessGrants);

public sealed record UpdateMentorRequest(Guid NewMentorUserId, string NewMentorName);
public sealed record CreateAccessGrantRequest(Guid UserId, string AclGroup, string ScopeDescription);

public sealed class GetManagementOnboardingsQueryHandler(
    IProgressEventReadStore progressReadStore,
    IManagementDataStore managementStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    private static readonly (int OrderIndex, string StepKey, string Title)[] CanonicalSteps =
    [
        (1, "step-1-company", "Über VIACO"),
        (2, "step-2-products", "Produkte"),
        (3, "step-3-partners", "Partner"),
        (4, "step-4-culture", "Unternehmenskultur"),
        (5, "step-5-team-org", "Team & Organisation"),
        (6, "step-6-technical", "Technische Einführung"),
        (7, "step-7-handoff", "Abschluss")
    ];

    public async Task<IReadOnlyList<OnboardingEmployeeDetailDto>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var assignments = await progressReadStore.GetAssignmentsAsync(tenantContext.TenantId, cancellationToken);
        var events = await progressReadStore.GetProgressEventsAsync(tenantContext.TenantId, cancellationToken);
        var activeGrants = await managementStore.AccessGrants
            .Where(g => g.TenantId == tenantContext.TenantId && g.IsActive)
            .ToListAsync(cancellationToken);

        var completedByAssignment = events
            .Where(e => string.Equals(e.EventType, "STEP_COMPLETED", StringComparison.OrdinalIgnoreCase))
            .GroupBy(e => e.AssignmentId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.StepKey).ToHashSet(StringComparer.OrdinalIgnoreCase));

        return assignments.Select(a =>
        {
            var completedSet = completedByAssignment.TryGetValue(a.AssignmentId, out var set)
                ? set
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var checklist = CanonicalSteps
                .Select(s => new ChecklistStepStatusDto(s.OrderIndex, s.StepKey, s.Title, completedSet.Contains(s.StepKey)))
                .ToList();

            var completedCount = checklist.Count(c => c.Completed);
            var status = completedCount >= CanonicalSteps.Length ? "Abgeschlossen" : "Aktiv";

            var foundationPct = (int)Math.Round(checklist.Take(4).Count(c => c.Completed) / 4.0 * 100);
            var teamTechPct = (int)Math.Round(checklist.Skip(4).Take(2).Count(c => c.Completed) / 2.0 * 100);
            var handoffPct = checklist[6].Completed ? 100 : 0;

            var indicators = new QualitativeIndicatorDto[]
            {
                new("Unternehmens- & Produktbasis", foundationPct),
                new("Team- & Systemintegration", teamTechPct),
                new("Übergabe-Bereitschaft", handoffPct)
            };

            var userGrants = activeGrants
                .Where(g => g.UserId == a.EmployeeUserId)
                .Select(g => g.AclGroup)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return new OnboardingEmployeeDetailDto(
                a.AssignmentId,
                a.EmployeeUserId,
                a.EmployeeName,
                a.RoleKey,
                a.TeamKey,
                a.MentorName,
                a.Location,
                a.AssignedAtUtc,
                completedCount,
                CanonicalSteps.Length,
                status,
                checklist,
                indicators,
                userGrants);
        }).ToList();
    }
}

public sealed class CreateAssignmentManagementHandler(
    IProgressEventReadStore progressStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public Task<JourneyAssignmentSummaryDto> HandleAsync(
        CreateAssignmentContractRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);
        return progressStore.AssignJourneyAsync(request, cancellationToken);
    }
}

public sealed class UpdateMentorManagementHandler(
    IProgressEventReadStore progressStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public Task<UpdateAssignmentMentorResult?> HandleAsync(
        Guid assignmentId,
        UpdateMentorRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);
        return progressStore.UpdateMentorAsync(
            assignmentId,
            request.NewMentorUserId,
            request.NewMentorName,
            cancellationToken);
    }
}

public sealed class GrantAccessHandler(
    IManagementDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<AccessGrant> HandleAsync(
        CreateAccessGrantRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var existing = await dataStore.AccessGrants
            .FirstOrDefaultAsync(
                g => g.TenantId == tenantContext.TenantId &&
                     g.UserId == request.UserId &&
                     g.AclGroup == request.AclGroup.Trim() &&
                     g.IsActive,
                cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var grant = new AccessGrant(
            Guid.NewGuid(),
            tenantContext.TenantId,
            request.UserId,
            request.AclGroup,
            request.ScopeDescription,
            tenantContext.UserId,
            DateTimeOffset.UtcNow);

        dataStore.AddEntity(grant);
        await dataStore.SaveChangesAsync(cancellationToken);
        return grant;
    }
}

public sealed class RevokeAccessHandler(
    IManagementDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    public async Task<bool> HandleAsync(
        Guid grantId,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var grant = await dataStore.AccessGrants
            .FirstOrDefaultAsync(g => g.Id == grantId && g.TenantId == tenantContext.TenantId, cancellationToken);

        if (grant is null)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        grant.Revoke(now);
        await dataStore.SaveChangesAsync(cancellationToken);

        await outboxPublisher.EnqueueAsync(
            DomainEventEnvelope.Create(
                tenantContext.TenantId,
                "SourceAccessRevoked",
                new { grant.Id, grant.UserId, grant.AclGroup, RevokedAtUtc = now },
                idempotencyKey: $"access-revoke-{grant.Id}"),
            cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return true;
    }
}
