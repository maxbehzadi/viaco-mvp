using System.Text.Json;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Outbox;
using Viaco.Shared.Rag;

namespace Viaco.Modules.Knowledge.Infrastructure.Rag;

public sealed class QdrantHybridIndexOutboxConsumer(
    IQdrantHybridIndexClient qdrantClient,
    IPublishedKnowledgeReadStore knowledgeReadStore) : IOutboxConsumer
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string ConsumerName => "qdrant-hybrid-indexer";

    public IReadOnlyCollection<string> SubscribedEventTypes =>
    [
        "KnowledgeRevisionPublished",
        "SourceDeleted"
    ];

    public async Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        if (string.Equals(message.EventType, "SourceDeleted", StringComparison.OrdinalIgnoreCase))
        {
            var deleted = JsonSerializer.Deserialize<SourceDeletedEvent>(message.PayloadJson, SerializerOptions)
                ?? throw new InvalidOperationException("Invalid SourceDeleted payload.");
            await qdrantClient.DeleteByRevisionAsync(deleted.TenantId, deleted.RevisionId, cancellationToken);
            return;
        }

        if (!string.Equals(message.EventType, "KnowledgeRevisionPublished", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var published = JsonSerializer.Deserialize<KnowledgeRevisionPublishedEvent>(message.PayloadJson, SerializerOptions)
            ?? throw new InvalidOperationException("Invalid KnowledgeRevisionPublished payload.");

        // Enforce non-negotiable guardrail: verify canonical PostgreSQL record is PUBLISHED & human-approved
        var canonical = await knowledgeReadStore.GetRevisionAsync(
            published.TenantId,
            published.RevisionId,
            cancellationToken);

        if (canonical is null ||
            !string.Equals(canonical.Status, "PUBLISHED", StringComparison.OrdinalIgnoreCase) ||
            canonical.ApprovedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"Refusing to index revision '{published.RevisionId}': canonical status must be PUBLISHED with ApprovedByUserId.");
        }

        var textForEmbedding = $"{canonical.Title}\n{published.ContentText}";
        var pointId = QdrantPointIdGenerator.CreateDeterministic(canonical.TenantId, canonical.Id, chunkIndex: 0);

        var point = new QdrantHybridPoint(
            Id: pointId,
            DenseVector: DeterministicVectorizer.CreateDenseVector(textForEmbedding),
            SparseTerms: DeterministicVectorizer.CreateSparseTerms(textForEmbedding),
            Payload: new QdrantPointPayload(
                TenantId: canonical.TenantId,
                RevisionId: canonical.Id,
                KnowledgeUnitId: canonical.KnowledgeUnitId,
                RevisionNo: canonical.RevisionNo,
                Status: canonical.Status,
                ProductKey: canonical.ProductKey,
                FeatureKey: canonical.FeatureKey,
                AclGroups: canonical.AllowedAclGroups,
                StepKeys: canonical.StepKeys,
                ApprovedByUserId: canonical.ApprovedByUserId,
                SourceUri: canonical.SourceUri,
                LineRange: canonical.LineRange,
                ChunkExcerpt: published.ContentText));

        await qdrantClient.UpsertAsync([point], cancellationToken);
    }
}
