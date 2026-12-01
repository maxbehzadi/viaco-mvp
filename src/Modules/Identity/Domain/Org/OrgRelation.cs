using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Domain.Org;

public enum OrgRelationType
{
    MEMBER_OF,
    REPORTS_TO,
    MANAGES,
    OWNS,
    HAS_COMPONENT,
    IMPLEMENTS,
    ASSIGNED_TO,
    ABOUT_FEATURE,
    CAUSED_BY,
    RESOLVED_BY,
    SUPERSEDES,
    EVIDENCED_BY,
    REQUIRES,
    TEACHES
}

public static class OrgRelationTypeParser
{
    public static OrgRelationType ParseStrict(string value)
    {
        if (Enum.TryParse<OrgRelationType>(value?.Trim(), ignoreCase: false, out var parsed) &&
            Enum.IsDefined(parsed))
        {
            return parsed;
        }

        throw new ArgumentException($"Unsupported canonical relationship type '{value}'.", nameof(value));
    }
}

public sealed class OrgRelation : ITenantEntity
{
    private OrgRelation()
    {
        EvidenceSource = string.Empty;
    }

    public OrgRelation(
        Guid id,
        Guid tenantId,
        OrgRelationType relationType,
        Guid sourceEntityId,
        Guid targetEntityId,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validToUtc,
        string evidenceSource)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        if (validFromUtc.HasValue && validToUtc.HasValue && validToUtc.Value < validFromUtc.Value)
        {
            throw new ArgumentException("ValidToUtc cannot be earlier than ValidFromUtc.");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        RelationType = relationType;
        SourceEntityId = sourceEntityId;
        TargetEntityId = targetEntityId;
        ValidFromUtc = validFromUtc;
        ValidToUtc = validToUtc;
        EvidenceSource = evidenceSource.Trim();
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public OrgRelationType RelationType { get; private set; }
    public Guid SourceEntityId { get; private set; }
    public Guid TargetEntityId { get; private set; }
    public DateTimeOffset? ValidFromUtc { get; private set; }
    public DateTimeOffset? ValidToUtc { get; private set; }
    public string EvidenceSource { get; private set; }

    public bool IsActiveAt(DateTimeOffset atUtc)
        => (!ValidFromUtc.HasValue || ValidFromUtc.Value <= atUtc) &&
           (!ValidToUtc.HasValue || ValidToUtc.Value > atUtc);
}

public sealed class OrgRelationGraphValidator
{
    public void ValidateAcyclicReportsTo(
        IEnumerable<OrgRelation> existingRelations,
        OrgRelation candidate,
        DateTimeOffset? referenceUtc = null)
    {
        if (candidate.RelationType != OrgRelationType.REPORTS_TO)
        {
            return;
        }

        var now = referenceUtc ?? DateTimeOffset.UtcNow;
        if (!candidate.IsActiveAt(now))
        {
            return;
        }

        if (candidate.SourceEntityId == candidate.TargetEntityId)
        {
            throw new InvalidOperationException("REPORTS_TO relation cannot form a self-cycle.");
        }

        var adjacency = new Dictionary<Guid, List<Guid>>();
        foreach (var edge in existingRelations)
        {
            if (edge.TenantId != candidate.TenantId ||
                edge.RelationType != OrgRelationType.REPORTS_TO ||
                !edge.IsActiveAt(now))
            {
                continue;
            }

            if (!adjacency.TryGetValue(edge.SourceEntityId, out var targets))
            {
                targets = [];
                adjacency[edge.SourceEntityId] = targets;
            }

            targets.Add(edge.TargetEntityId);
        }

        // Check if TargetEntityId can already reach SourceEntityId via active REPORTS_TO edges.
        var visited = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(candidate.TargetEntityId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current))
            {
                continue;
            }

            if (current == candidate.SourceEntityId)
            {
                throw new InvalidOperationException(
                    $"REPORTS_TO relation from {candidate.SourceEntityId} to {candidate.TargetEntityId} would introduce a cycle.");
            }

            if (adjacency.TryGetValue(current, out var nextNodes))
            {
                foreach (var next in nextNodes)
                {
                    if (!visited.Contains(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
        }
    }
}
