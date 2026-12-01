using System.Text.Json;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Domain.Org;

public enum OrgImportBatchStatus
{
    Staged = 0,
    Published = 1
}

public sealed record StagedOrgEntityDto(
    string EntityType,
    string ExternalKey,
    string Name,
    string? ParentExternalKey = null,
    string? Email = null,
    string? Role = null,
    string? Location = null,
    string? Metadata = null);

public sealed record StagedOrgRelationDto(
    string RelationType,
    string SourceExternalKey,
    string TargetExternalKey,
    DateTimeOffset? ValidFromUtc = null,
    DateTimeOffset? ValidToUtc = null,
    string EvidenceSource = "org-import");

public sealed record StagedOrgImportPayload(
    IReadOnlyList<StagedOrgEntityDto> Entities,
    IReadOnlyList<StagedOrgRelationDto> Relations);

public sealed record OrgImportDiffItem(
    string EntityType,
    string ExternalKey,
    string Name,
    string? PreviousName);

public sealed record OrgImportDiffResult(
    Guid BatchId,
    OrgImportBatchStatus Status,
    IReadOnlyList<OrgImportDiffItem> Added,
    IReadOnlyList<OrgImportDiffItem> Updated,
    IReadOnlyList<OrgImportDiffItem> Unchanged,
    IReadOnlyList<string> ValidationErrors);

public sealed class OrgImportBatch : ITenantEntity
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private OrgImportBatch()
    {
        SourceName = string.Empty;
        PayloadJson = string.Empty;
    }

    public OrgImportBatch(
        Guid id,
        Guid tenantId,
        Guid createdByUserId,
        string sourceName,
        StagedOrgImportPayload payload,
        DateTimeOffset createdAtUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        CreatedByUserId = createdByUserId;
        SourceName = sourceName.Trim();
        Status = OrgImportBatchStatus.Staged;
        PayloadJson = JsonSerializer.Serialize(payload, SerializerOptions);
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string SourceName { get; private set; }
    public OrgImportBatchStatus Status { get; private set; }
    public string PayloadJson { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public StagedOrgImportPayload GetPayload()
        => JsonSerializer.Deserialize<StagedOrgImportPayload>(PayloadJson, SerializerOptions)
           ?? new StagedOrgImportPayload([], []);

    public void MarkPublished(DateTimeOffset publishedAtUtc)
    {
        if (Status == OrgImportBatchStatus.Published)
        {
            throw new InvalidOperationException("Org import batch has already been published.");
        }

        Status = OrgImportBatchStatus.Published;
        PublishedAtUtc = publishedAtUtc;
    }
}
