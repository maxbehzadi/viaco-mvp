using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Domain;
using Viaco.Shared.Journey;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Application.Progress;

public sealed record AssignJourneyRequest(
    Guid EmployeeUserId,
    string EmployeeName,
    string RoleKey,
    string TeamKey,
    Guid? MentorUserId,
    string MentorName,
    string Location);

public sealed record JourneyStepViewDto(
    Guid StepId,
    int OrderIndex,
    string StepKey,
    string Title,
    string Subtitle,
    string TimelineBadge,
    string State,
    string? ContentMarkdown);

public sealed record MyJourneyViewDto(
    Guid AssignmentId,
    Guid TenantId,
    int PinnedTemplateVersionNo,
    string RoleKey,
    string MentorName,
    int CompletedCount,
    int TotalSteps,
    IReadOnlyList<JourneyStepViewDto> Steps);

public sealed record CompleteStepResultDto(
    Guid AssignmentId,
    string CompletedStepKey,
    int CompletedCount,
    int TotalSteps,
    string? UnlockedNextStepKey);

public sealed class AssignJourneyHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    public async Task<JourneyAssignment> HandleAsync(
        AssignJourneyRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var template = await dataStore.JourneyTemplates
            .Include(t => t.Steps)
            .Where(t => t.TenantId == tenantContext.TenantId && t.RoleKey == request.RoleKey && t.IsActive)
            .OrderByDescending(t => t.VersionNo)
            .FirstOrDefaultAsync(cancellationToken);

        if (template is null)
        {
            template = JourneyTemplate.CreateDefault(tenantContext.TenantId, request.RoleKey, versionNo: 1);
            dataStore.AddEntity(template);
        }

        var existing = await dataStore.JourneyAssignments
            .FirstOrDefaultAsync(
                a => a.TenantId == tenantContext.TenantId && a.EmployeeUserId == request.EmployeeUserId,
                cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var assignment = new JourneyAssignment(
            Guid.NewGuid(),
            tenantContext.TenantId,
            request.EmployeeUserId,
            request.EmployeeName,
            request.RoleKey,
            request.TeamKey,
            template.Id,
            template.VersionNo,
            request.MentorUserId,
            request.MentorName,
            request.Location,
            DateTimeOffset.UtcNow);

        dataStore.AddEntity(assignment);
        await dataStore.SaveChangesAsync(cancellationToken);

        await outboxPublisher.EnqueueAsync(
            DomainEventEnvelope.Create(
                tenantContext.TenantId,
                "JourneyAssigned",
                new { assignment.Id, assignment.EmployeeUserId, assignment.PinnedTemplateVersionNo },
                idempotencyKey: $"assign-{assignment.Id}"),
            cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return assignment;
    }
}

public sealed class GetMyJourneyHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<MyJourneyViewDto?> HandleAsync(CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var assignment = await EnsureOrLoadAssignmentAsync(cancellationToken);
        var steps = await dataStore.JourneySteps
            .Where(s => s.TenantId == tenantContext.TenantId && s.TemplateId == assignment.TemplateId)
            .OrderBy(s => s.OrderIndex)
            .ToListAsync(cancellationToken);

        var completedKeys = (await dataStore.ProgressEvents
            .Where(e => e.TenantId == tenantContext.TenantId &&
                        e.AssignmentId == assignment.Id &&
                        e.EventType == "STEP_COMPLETED")
            .Select(e => e.StepKey)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var activeAssigned = false;
        var views = new List<JourneyStepViewDto>(steps.Count);

        foreach (var step in steps)
        {
            string state;
            if (completedKeys.Contains(step.StepKey))
            {
                state = "Completed";
            }
            else if (!activeAssigned)
            {
                state = "Active";
                activeAssigned = true;
            }
            else
            {
                state = "Locked";
            }

            views.Add(new JourneyStepViewDto(
                step.Id,
                step.OrderIndex,
                step.StepKey,
                step.Title,
                step.Subtitle,
                step.TimelineBadge,
                state,
                ContentMarkdown: state == "Locked" ? null : step.ContentMarkdown));
        }

        return new MyJourneyViewDto(
            assignment.Id,
            assignment.TenantId,
            assignment.PinnedTemplateVersionNo,
            assignment.RoleKey,
            assignment.MentorName,
            completedKeys.Count,
            steps.Count,
            views);
    }

    internal async Task<JourneyAssignment> EnsureOrLoadAssignmentAsync(CancellationToken cancellationToken)
    {
        var assignment = await dataStore.JourneyAssignments
            .FirstOrDefaultAsync(
                a => a.TenantId == tenantContext.TenantId && a.EmployeeUserId == tenantContext.UserId,
                cancellationToken);

        if (assignment is not null)
        {
            return assignment;
        }

        const string defaultRoleKey = "engineering-onboarding";
        var template = await dataStore.JourneyTemplates
            .Where(t => t.TenantId == tenantContext.TenantId && t.RoleKey == defaultRoleKey)
            .OrderByDescending(t => t.VersionNo)
            .FirstOrDefaultAsync(cancellationToken);

        if (template is null)
        {
            template = JourneyTemplate.CreateDefault(tenantContext.TenantId, defaultRoleKey, 1);
            dataStore.AddEntity(template);
        }

        assignment = new JourneyAssignment(
            Guid.NewGuid(),
            tenantContext.TenantId,
            tenantContext.UserId,
            string.IsNullOrWhiteSpace(tenantContext.DisplayName) ? "New Hire" : tenantContext.DisplayName,
            defaultRoleKey,
            "team-platform",
            template.Id,
            template.VersionNo,
            Guid.Parse("10000000-0000-0000-0000-000000000002"),
            "Alex Gruber",
            "Wien",
            DateTimeOffset.UtcNow);

        dataStore.AddEntity(assignment);
        await dataStore.SaveChangesAsync(cancellationToken);
        return assignment;
    }
}

public sealed class CompleteJourneyStepHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    public async Task<CompleteStepResultDto> HandleAsync(
        string stepKey,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var loader = new GetMyJourneyHandler(dataStore, tenantContext, guard);
        var assignment = await loader.EnsureOrLoadAssignmentAsync(cancellationToken);

        var steps = await dataStore.JourneySteps
            .Where(s => s.TenantId == tenantContext.TenantId && s.TemplateId == assignment.TemplateId)
            .OrderBy(s => s.OrderIndex)
            .ToListAsync(cancellationToken);

        var targetStep = steps.FirstOrDefault(s => string.Equals(s.StepKey, stepKey.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"Journey step '{stepKey}' does not exist in assigned template.");

        var completedEvents = await dataStore.ProgressEvents
            .Where(e => e.TenantId == tenantContext.TenantId &&
                        e.AssignmentId == assignment.Id &&
                        e.EventType == "STEP_COMPLETED")
            .ToListAsync(cancellationToken);

        var completedSet = completedEvents
            .Select(e => e.StepKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Enforce prerequisite completion for all earlier steps
        var unmetPrerequisite = steps
            .Where(s => s.OrderIndex < targetStep.OrderIndex)
            .FirstOrDefault(s => !completedSet.Contains(s.StepKey));

        if (unmetPrerequisite is not null)
        {
            throw new PrerequisiteNotMetException(
                $"Cannot complete '{targetStep.StepKey}' before prerequisite '{unmetPrerequisite.StepKey}' is completed.");
        }

        if (!completedSet.Contains(targetStep.StepKey))
        {
            var progressEvent = new ProgressEvent(
                Guid.NewGuid(),
                tenantContext.TenantId,
                assignment.Id,
                tenantContext.UserId,
                targetStep.StepKey,
                targetStep.OrderIndex,
                "STEP_COMPLETED",
                DateTimeOffset.UtcNow);

            dataStore.AddEntity(progressEvent);
            await dataStore.SaveChangesAsync(cancellationToken);
            completedSet.Add(targetStep.StepKey);

            await outboxPublisher.EnqueueAsync(
                DomainEventEnvelope.Create(
                    tenantContext.TenantId,
                    "StepCompleted",
                    new { assignment.Id, assignment.EmployeeUserId, targetStep.StepKey, progressEvent.OccurredAtUtc },
                    idempotencyKey: $"step-{assignment.Id}-{targetStep.StepKey}"),
                cancellationToken);
            await outboxDb.SaveChangesAsync(cancellationToken);
        }

        var nextStep = steps.FirstOrDefault(s => s.OrderIndex == targetStep.OrderIndex + 1);
        return new CompleteStepResultDto(
            assignment.Id,
            targetStep.StepKey,
            completedSet.Count,
            steps.Count,
            nextStep?.StepKey);
    }
}

public sealed class ProgressEventReadStore(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb) : IProgressEventReadStore
{
    public async Task<IReadOnlyList<ProgressEventDto>> GetProgressEventsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        return await dataStore.ProgressEvents
            .IgnoreQueryFilters()
            .Where(e => e.TenantId == tenantId)
            .OrderBy(e => e.OccurredAtUtc)
            .Select(e => new ProgressEventDto(
                e.Id,
                e.TenantId,
                e.AssignmentId,
                e.EmployeeUserId,
                e.StepKey,
                e.StepOrderIndex,
                e.EventType,
                e.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JourneyAssignmentSummaryDto>> GetAssignmentsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var assignments = await dataStore.JourneyAssignments
            .IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId)
            .OrderBy(a => a.EmployeeName)
            .ToListAsync(cancellationToken);

        var events = await dataStore.ProgressEvents
            .IgnoreQueryFilters()
            .Where(e => e.TenantId == tenantId && e.EventType == "STEP_COMPLETED")
            .ToListAsync(cancellationToken);

        var stepCounts = await dataStore.JourneySteps
            .IgnoreQueryFilters()
            .Where(s => s.TenantId == tenantId)
            .GroupBy(s => s.TemplateId)
            .Select(g => new { TemplateId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TemplateId, x => x.Count, cancellationToken);

        return assignments.Select(a =>
        {
            var completedKeys = events
                .Where(e => e.AssignmentId == a.Id)
                .OrderBy(e => e.StepOrderIndex)
                .Select(e => e.StepKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var totalSteps = stepCounts.GetValueOrDefault(a.TemplateId, 7);

            return new JourneyAssignmentSummaryDto(
                a.Id,
                a.TenantId,
                a.EmployeeUserId,
                a.EmployeeName,
                a.RoleKey,
                a.TeamKey,
                a.MentorUserId,
                a.MentorName,
                a.Location,
                a.PinnedTemplateVersionNo,
                a.AssignedAtUtc,
                completedKeys,
                totalSteps);
        }).ToList();
    }

    public async Task<JourneyAssignmentSummaryDto> AssignJourneyAsync(
        CreateAssignmentContractRequest request,
        CancellationToken cancellationToken = default)
    {
        var handler = new AssignJourneyHandler(dataStore, tenantContext, guard, outboxPublisher, outboxDb);
        var assignment = await handler.HandleAsync(new AssignJourneyRequest(
            request.EmployeeUserId,
            request.EmployeeName,
            request.RoleKey,
            request.TeamKey,
            request.MentorUserId,
            request.MentorName,
            request.Location), cancellationToken);

        var completedKeys = await dataStore.ProgressEvents
            .IgnoreQueryFilters()
            .Where(e => e.TenantId == tenantContext.TenantId &&
                        e.AssignmentId == assignment.Id &&
                        e.EventType == "STEP_COMPLETED")
            .Select(e => e.StepKey)
            .ToArrayAsync(cancellationToken);

        return new JourneyAssignmentSummaryDto(
            assignment.Id,
            assignment.TenantId,
            assignment.EmployeeUserId,
            assignment.EmployeeName,
            assignment.RoleKey,
            assignment.TeamKey,
            assignment.MentorUserId,
            assignment.MentorName,
            assignment.Location,
            assignment.PinnedTemplateVersionNo,
            assignment.AssignedAtUtc,
            completedKeys,
            7);
    }

    public async Task<UpdateAssignmentMentorResult?> UpdateMentorAsync(
        Guid assignmentId,
        Guid newMentorUserId,
        string newMentorName,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var assignment = await dataStore.JourneyAssignments
            .FirstOrDefaultAsync(
                a => a.Id == assignmentId && a.TenantId == tenantContext.TenantId,
                cancellationToken);

        if (assignment is null)
        {
            return null;
        }

        var (previousMentorId, revokedContextId) = assignment.ReassignMentor(newMentorUserId, newMentorName);
        var now = DateTimeOffset.UtcNow;

        dataStore.AddEntity(new MentorContextRevocation(
            Guid.NewGuid(),
            tenantContext.TenantId,
            assignment.Id,
            previousMentorId,
            revokedContextId,
            now));

        await dataStore.SaveChangesAsync(cancellationToken);

        await outboxPublisher.EnqueueAsync(
            DomainEventEnvelope.Create(
                tenantContext.TenantId,
                "MentorContextRevoked",
                new { assignment.Id, previousMentorId, newMentorUserId, revokedContextId, now },
                idempotencyKey: $"mentor-revoke-{revokedContextId}"),
            cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return new UpdateAssignmentMentorResult(
            assignment.Id,
            previousMentorId,
            newMentorUserId,
            assignment.MentorName,
            revokedContextId);
    }
}
