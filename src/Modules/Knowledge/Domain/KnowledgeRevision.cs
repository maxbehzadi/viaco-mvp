using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Domain;

public sealed class KnowledgeRevision : ITenantEntity
{
    private KnowledgeRevision()
    {
        Title = string.Empty;
        Problem = string.Empty;
        Solution = string.Empty;
        ProductKey = string.Empty;
        FeatureKey = string.Empty;
        Status = "PUBLISHED";
        SourceUri = string.Empty;
        LineRange = string.Empty;
    }

    public KnowledgeRevision(
        Guid id,
        Guid tenantId,
        Guid knowledgeUnitId,
        int revisionNo,
        string title,
        string problem,
        string? rootCause,
        string solution,
        string productKey,
        string featureKey,
        IReadOnlyCollection<string> allowedAclGroups,
        IReadOnlyCollection<string> stepKeys,
        Guid authorUserId,
        Guid approvedByUserId,
        Guid? supersedesRevisionId,
        string sourceUri,
        string lineRange,
        DateTimeOffset publishedAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        if (approvedByUserId == Guid.Empty) throw new ArgumentException("ApprovedByUserId is required before publishing.", nameof(approvedByUserId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        KnowledgeUnitId = knowledgeUnitId == Guid.Empty ? Guid.NewGuid() : knowledgeUnitId;
        RevisionNo = revisionNo;
        Title = title.Trim();
        Problem = problem.Trim();
        RootCause = rootCause?.Trim();
        Solution = solution.Trim();
        ProductKey = productKey.Trim();
        FeatureKey = featureKey.Trim();
        AllowedAclGroups = allowedAclGroups.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        StepKeys = stepKeys.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        AuthorUserId = authorUserId;
        ApprovedByUserId = approvedByUserId;
        Status = "PUBLISHED";
        SupersedesRevisionId = supersedesRevisionId;
        SourceUri = sourceUri.Trim();
        LineRange = lineRange.Trim();
        PublishedAtUtc = publishedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid KnowledgeUnitId { get; private set; }
    public int RevisionNo { get; private set; }
    public string Title { get; private set; }
    public string Problem { get; private set; }
    public string? RootCause { get; private set; }
    public string Solution { get; private set; }
    public string ProductKey { get; private set; }
    public string FeatureKey { get; private set; }
    public List<string> AllowedAclGroups { get; private set; } = [];
    public List<string> StepKeys { get; private set; } = [];
    public Guid AuthorUserId { get; private set; }
    public Guid ApprovedByUserId { get; private set; }
    public string Status { get; private set; }
    public Guid? SupersedesRevisionId { get; private set; }
    public string SourceUri { get; private set; }
    public string LineRange { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }

    public void MarkSuperseded() => Status = "SUPERSEDED";
    public void MarkRevoked() => Status = "REVOKED";
    public void UpdateAclGroups(IEnumerable<string> aclGroups) =>
        AllowedAclGroups = aclGroups.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}

public sealed class KnowledgeEvidence : ITenantEntity
{
    private KnowledgeEvidence()
    {
        SourceUri = string.Empty;
        Excerpt = string.Empty;
    }

    public KnowledgeEvidence(
        Guid id,
        Guid tenantId,
        Guid revisionId,
        string sourceUri,
        int startOffset,
        int endOffset,
        string excerpt)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        RevisionId = revisionId;
        SourceUri = sourceUri.Trim();
        StartOffset = startOffset;
        EndOffset = endOffset;
        Excerpt = excerpt.Trim();
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid RevisionId { get; private set; }
    public string SourceUri { get; private set; }
    public int StartOffset { get; private set; }
    public int EndOffset { get; private set; }
    public string Excerpt { get; private set; }
}
