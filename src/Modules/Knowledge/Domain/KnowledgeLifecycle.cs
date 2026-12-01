using System.Text.Json.Serialization;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Domain;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum KnowledgeLifecycleState
{
    DRAFT = 0,
    SUBMITTED = 1,
    TRIAGED = 2,
    IN_REVIEW = 3,
    APPROVED = 4,
    PUBLISHED = 5,
    REJECTED = 6,
    SUPERSEDED = 7,
    NEEDS_RECONCILIATION = 8
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CaptureChannel
{
    Text = 0,
    Voice = 1
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProposalRiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}

public sealed class CaptureSession : ITenantEntity
{
    private CaptureSession()
    {
        RawText = string.Empty;
        IdempotencyKey = string.Empty;
    }

    public CaptureSession(
        Guid id,
        Guid tenantId,
        Guid authorUserId,
        CaptureChannel channel,
        string rawText,
        string idempotencyKey,
        string? productKey = null,
        string? featureKey = null,
        DateTimeOffset? createdAtUtc = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        if (authorUserId == Guid.Empty)
        {
            throw new ArgumentException("AuthorUserId must be non-empty.", nameof(authorUserId));
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ArgumentException("IdempotencyKey must be non-empty.", nameof(idempotencyKey));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        AuthorUserId = authorUserId;
        Channel = channel;
        RawText = rawText.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        ProductKey = productKey?.Trim();
        FeatureKey = featureKey?.Trim();
        State = KnowledgeLifecycleState.DRAFT;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public CaptureChannel Channel { get; private set; }
    public string RawText { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string? ProductKey { get; private set; }
    public string? FeatureKey { get; private set; }
    public KnowledgeLifecycleState State { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? VoiceConsentGrantedAtUtc { get; private set; }
    public string? AudioStorageUri { get; private set; }
    public string? AudioEncryptionKeyId { get; private set; }
    public string? RetentionPolicy { get; private set; }
    public DateTimeOffset? AudioBlobPurgedAtUtc { get; private set; }
    public DateTimeOffset? TranscriptConfirmedAtUtc { get; private set; }

    public void UpdateTextAndTransition(string text, KnowledgeLifecycleState nextState)
    {
        RawText = text.Trim();
        State = nextState;
    }

    public void SetState(KnowledgeLifecycleState nextState) => State = nextState;

    public void AttachVoiceUpload(
        string storageUri,
        string encryptionKeyId,
        string draftTranscript,
        DateTimeOffset now)
    {
        VoiceConsentGrantedAtUtc = now;
        AudioStorageUri = storageUri;
        AudioEncryptionKeyId = encryptionKeyId;
        RetentionPolicy = "PURGE_ON_TRANSCRIPT_CONFIRM";
        RawText = draftTranscript.Trim();
    }

    public void ConfirmTranscriptAndPurgeAudio(string editedTranscript, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(editedTranscript))
        {
            throw new ArgumentException("Transcript cannot be empty.", nameof(editedTranscript));
        }

        RawText = editedTranscript.Trim();
        TranscriptConfirmedAtUtc = now;
        AudioStorageUri = null;
        AudioBlobPurgedAtUtc = now;
        State = KnowledgeLifecycleState.SUBMITTED;
    }
}

public sealed class KnowledgeProposal : ITenantEntity
{
    private static readonly IReadOnlyDictionary<KnowledgeLifecycleState, KnowledgeLifecycleState[]> AllowedTransitions =
        new Dictionary<KnowledgeLifecycleState, KnowledgeLifecycleState[]>
        {
            [KnowledgeLifecycleState.DRAFT] = [KnowledgeLifecycleState.SUBMITTED, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.SUBMITTED] = [KnowledgeLifecycleState.TRIAGED, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.TRIAGED] = [KnowledgeLifecycleState.IN_REVIEW, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.IN_REVIEW] = [KnowledgeLifecycleState.APPROVED, KnowledgeLifecycleState.NEEDS_RECONCILIATION, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.NEEDS_RECONCILIATION] = [KnowledgeLifecycleState.IN_REVIEW, KnowledgeLifecycleState.APPROVED, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.APPROVED] = [KnowledgeLifecycleState.PUBLISHED, KnowledgeLifecycleState.NEEDS_RECONCILIATION, KnowledgeLifecycleState.REJECTED],
            [KnowledgeLifecycleState.PUBLISHED] = [KnowledgeLifecycleState.SUPERSEDED],
            [KnowledgeLifecycleState.REJECTED] = [],
            [KnowledgeLifecycleState.SUPERSEDED] = []
        };

    private KnowledgeProposal()
    {
        Title = string.Empty;
        ProductKey = string.Empty;
        FeatureKey = string.Empty;
    }

    public KnowledgeProposal(
        Guid id,
        Guid tenantId,
        Guid captureSessionId,
        Guid authorUserId,
        string title,
        string productKey,
        string featureKey,
        IReadOnlyCollection<string> allowedAclGroups,
        ProposalRiskLevel riskLevel = ProposalRiskLevel.Medium)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        CaptureSessionId = captureSessionId;
        AuthorUserId = authorUserId;
        Title = string.IsNullOrWhiteSpace(title) ? "Untitled Knowledge Proposal" : title.Trim();
        ProductKey = string.IsNullOrWhiteSpace(productKey) ? "prod-viaco-platform" : productKey.Trim();
        FeatureKey = string.IsNullOrWhiteSpace(featureKey) ? "general" : featureKey.Trim();
        AllowedAclGroups = allowedAclGroups.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        RiskLevel = riskLevel;
        State = KnowledgeLifecycleState.DRAFT;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid CaptureSessionId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string Title { get; private set; }
    public string ProductKey { get; private set; }
    public string FeatureKey { get; private set; }
    public List<string> AllowedAclGroups { get; private set; } = [];
    public ProposalRiskLevel RiskLevel { get; private set; }
    public KnowledgeLifecycleState State { get; private set; }

    public string? Problem { get; private set; }
    public string? Context { get; private set; }
    public string? RootCause { get; private set; }
    public string? Solution { get; private set; }
    public string? EvidenceSpansJson { get; private set; }
    public decimal ConfidenceScore { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? RejectionReason { get; private set; }

    public void SetEvidenceSpansJson(string json) => EvidenceSpansJson = json;

    public void TransitionTo(KnowledgeLifecycleState nextState)
    {
        if (!AllowedTransitions.TryGetValue(State, out var allowed) || !allowed.Contains(nextState))
        {
            throw new InvalidOperationException(
                $"Illegal lifecycle transition from {State} to {nextState}.");
        }

        State = nextState;
    }

    public void ApplyExtraction(
        string problem,
        string context,
        string? rootCause,
        string solution,
        string? productKey,
        string? featureKey,
        decimal confidenceScore,
        ProposalRiskLevel riskLevel)
    {
        Problem = problem;
        Context = context;
        RootCause = rootCause;
        Solution = solution;
        if (!string.IsNullOrWhiteSpace(productKey)) ProductKey = productKey.Trim();
        if (!string.IsNullOrWhiteSpace(featureKey)) FeatureKey = featureKey.Trim();
        ConfidenceScore = confidenceScore;
        RiskLevel = riskLevel;
    }

    public void RecordApproval(Guid reviewerUserId, DateTimeOffset approvedAtUtc)
    {
        ApprovedByUserId = reviewerUserId;
        ApprovedAtUtc = approvedAtUtc;
    }

    public void RecordRejection(string reason)
    {
        RejectionReason = reason;
    }
}
