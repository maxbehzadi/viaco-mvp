namespace Viaco.Shared.Knowledge;

public sealed record KnowledgeRevisionDto(
    Guid Id,
    Guid TenantId,
    Guid KnowledgeUnitId,
    int RevisionNo,
    string Title,
    string Problem,
    string? RootCause,
    string Solution,
    string ProductKey,
    string FeatureKey,
    string[] AllowedAclGroups,
    string[] StepKeys,
    Guid AuthorUserId,
    Guid ApprovedByUserId,
    string Status,
    Guid? SupersedesRevisionId,
    string SourceUri,
    string LineRange,
    DateTimeOffset PublishedAtUtc);

public sealed record KnowledgeRevisionPublishedEvent(
    Guid RevisionId,
    Guid TenantId,
    Guid KnowledgeUnitId,
    int RevisionNo,
    string Title,
    string ContentText,
    string ProductKey,
    string FeatureKey,
    string[] AllowedAclGroups,
    string[] StepKeys,
    Guid ApprovedByUserId,
    Guid? SupersedesRevisionId,
    string SourceUri,
    string LineRange,
    DateTimeOffset PublishedAtUtc);

public sealed record SourceDeletedEvent(
    Guid TenantId,
    Guid RevisionId,
    string Reason,
    DateTimeOffset DeletedAtUtc);

public interface IPublishedKnowledgeReadStore
{
    Task<KnowledgeRevisionDto?> GetRevisionAsync(
        Guid tenantId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeRevisionDto>> GetPublishedRevisionsAsync(
        Guid tenantId,
        IReadOnlyCollection<string> userAclGroups,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeRevisionDto>> GetRevisionsByIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> revisionIds,
        IReadOnlyCollection<string> userAclGroups,
        CancellationToken cancellationToken = default);
}
