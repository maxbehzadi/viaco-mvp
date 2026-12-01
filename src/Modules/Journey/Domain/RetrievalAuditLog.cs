using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Domain;

public sealed class RetrievalAuditLog : ITenantEntity
{
    private RetrievalAuditLog()
    {
        StepKey = string.Empty;
        QueryHash = string.Empty;
        CandidateRevisionIdsJson = "[]";
        AuthorizedRevisionIdsJson = "[]";
        DroppedByPostCheckIdsJson = "[]";
    }

    public RetrievalAuditLog(
        Guid id,
        Guid tenantId,
        Guid userId,
        string stepKey,
        string queryHash,
        string candidateRevisionIdsJson,
        string authorizedRevisionIdsJson,
        string droppedByPostCheckIdsJson,
        bool abstained,
        DateTimeOffset timestampUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        UserId = userId;
        StepKey = stepKey.Trim();
        QueryHash = queryHash;
        CandidateRevisionIdsJson = candidateRevisionIdsJson;
        AuthorizedRevisionIdsJson = authorizedRevisionIdsJson;
        DroppedByPostCheckIdsJson = droppedByPostCheckIdsJson;
        Abstained = abstained;
        TimestampUtc = timestampUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string StepKey { get; private set; }
    public string QueryHash { get; private set; }
    public string CandidateRevisionIdsJson { get; private set; }
    public string AuthorizedRevisionIdsJson { get; private set; }
    public string DroppedByPostCheckIdsJson { get; private set; }
    public bool Abstained { get; private set; }
    public DateTimeOffset TimestampUtc { get; private set; }
}
