using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Domain;

public sealed class PrerequisiteNotMetException(string message) : Exception(message);

public sealed class JourneyAssignment : ITenantEntity
{
    private JourneyAssignment()
    {
        EmployeeName = string.Empty;
        RoleKey = string.Empty;
        TeamKey = string.Empty;
        MentorName = string.Empty;
        Location = string.Empty;
    }

    public JourneyAssignment(
        Guid id,
        Guid tenantId,
        Guid employeeUserId,
        string employeeName,
        string roleKey,
        string teamKey,
        Guid templateId,
        int pinnedTemplateVersionNo,
        Guid? mentorUserId,
        string mentorName,
        string location,
        DateTimeOffset assignedAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        if (employeeUserId == Guid.Empty) throw new ArgumentException("EmployeeUserId must be non-empty.", nameof(employeeUserId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        EmployeeUserId = employeeUserId;
        EmployeeName = employeeName.Trim();
        RoleKey = roleKey.Trim();
        TeamKey = teamKey.Trim();
        TemplateId = templateId;
        PinnedTemplateVersionNo = pinnedTemplateVersionNo;
        MentorUserId = mentorUserId;
        MentorName = mentorName.Trim();
        Location = location.Trim();
        AssignedAtUtc = assignedAtUtc;
        ActiveMentorContextId = Guid.NewGuid();
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeUserId { get; private set; }
    public string EmployeeName { get; private set; }
    public string RoleKey { get; private set; }
    public string TeamKey { get; private set; }
    public Guid TemplateId { get; private set; }
    public int PinnedTemplateVersionNo { get; private set; }
    public Guid? MentorUserId { get; private set; }
    public string MentorName { get; private set; }
    public string Location { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
    public Guid ActiveMentorContextId { get; private set; }

    public (Guid? PreviousMentorId, Guid RevokedContextId) ReassignMentor(Guid newMentorUserId, string newMentorName)
    {
        var previousMentorId = MentorUserId;
        var revokedContextId = ActiveMentorContextId;

        MentorUserId = newMentorUserId;
        MentorName = newMentorName.Trim();
        ActiveMentorContextId = Guid.NewGuid();

        return (previousMentorId, revokedContextId);
    }
}

public sealed class ProgressEvent : ITenantEntity
{
    private ProgressEvent()
    {
        StepKey = string.Empty;
        EventType = string.Empty;
    }

    public ProgressEvent(
        Guid id,
        Guid tenantId,
        Guid assignmentId,
        Guid employeeUserId,
        string stepKey,
        int stepOrderIndex,
        string eventType,
        DateTimeOffset occurredAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        AssignmentId = assignmentId;
        EmployeeUserId = employeeUserId;
        StepKey = stepKey.Trim();
        StepOrderIndex = stepOrderIndex;
        EventType = eventType.Trim();
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid EmployeeUserId { get; private set; }
    public string StepKey { get; private set; }
    public int StepOrderIndex { get; private set; }
    public string EventType { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}

public sealed class MentorContextRevocation : ITenantEntity
{
    private MentorContextRevocation() { }

    public MentorContextRevocation(
        Guid id,
        Guid tenantId,
        Guid assignmentId,
        Guid? revokedMentorUserId,
        Guid revokedContextId,
        DateTimeOffset revokedAtUtc)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        AssignmentId = assignmentId;
        RevokedMentorUserId = revokedMentorUserId;
        RevokedContextId = revokedContextId;
        RevokedAtUtc = revokedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid? RevokedMentorUserId { get; private set; }
    public Guid RevokedContextId { get; private set; }
    public DateTimeOffset RevokedAtUtc { get; private set; }
}
