namespace Viaco.Shared.Journey;

public sealed record ProgressEventDto(
    Guid Id,
    Guid TenantId,
    Guid AssignmentId,
    Guid EmployeeUserId,
    string StepKey,
    int StepOrderIndex,
    string EventType,
    DateTimeOffset OccurredAtUtc);

public sealed record JourneyAssignmentSummaryDto(
    Guid AssignmentId,
    Guid TenantId,
    Guid EmployeeUserId,
    string EmployeeName,
    string RoleKey,
    string TeamKey,
    Guid? MentorUserId,
    string MentorName,
    string Location,
    int PinnedTemplateVersionNo,
    DateTimeOffset AssignedAtUtc,
    string[] CompletedStepKeys,
    int TotalSteps);

public sealed record CreateAssignmentContractRequest(
    Guid EmployeeUserId,
    string EmployeeName,
    string RoleKey,
    string TeamKey,
    Guid? MentorUserId,
    string MentorName,
    string Location);

public sealed record UpdateAssignmentMentorResult(
    Guid AssignmentId,
    Guid? PreviousMentorUserId,
    Guid NewMentorUserId,
    string NewMentorName,
    Guid RevokedMentorContextId);

public interface IProgressEventReadStore
{
    Task<IReadOnlyList<ProgressEventDto>> GetProgressEventsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JourneyAssignmentSummaryDto>> GetAssignmentsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<JourneyAssignmentSummaryDto> AssignJourneyAsync(
        CreateAssignmentContractRequest request,
        CancellationToken cancellationToken = default);

    Task<UpdateAssignmentMentorResult?> UpdateMentorAsync(
        Guid assignmentId,
        Guid newMentorUserId,
        string newMentorName,
        CancellationToken cancellationToken = default);
}
