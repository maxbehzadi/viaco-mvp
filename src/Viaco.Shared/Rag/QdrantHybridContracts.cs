using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Viaco.Shared.Rag;

public static partial class QdrantPointIdGenerator
{
    public static Guid CreateDeterministic(Guid tenantId, Guid revisionId, int chunkIndex)
    {
        var input = Encoding.UTF8.GetBytes($"{tenantId:N}:{revisionId:N}:{chunkIndex}");
        var hash = SHA256.HashData(input);
        Span<byte> bytes = stackalloc byte[16];
        hash.AsSpan(0, 16).CopyTo(bytes);
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50); // Version 5 bits
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // RFC 4122 variant
        return new Guid(bytes);
    }
}

public static partial class DeterministicVectorizer
{
    private const int VectorDim = 64;

    [GeneratedRegex(@"[\p{L}\p{N}_\-]+")]
    private static partial Regex TokenRegex();

    public static string[] Tokenize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        return TokenRegex().Matches(text.ToLowerInvariant())
            .Select(m => m.Value)
            .Where(t => t.Length >= 2)
            .ToArray();
    }

    public static float[] CreateDenseVector(string text)
    {
        var vec = new float[VectorDim];
        foreach (var token in Tokenize(text))
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            var bucket = BitConverter.ToUInt16(hash, 0) % VectorDim;
            var sign = (hash[2] & 1) == 0 ? 1.0f : -1.0f;
            vec[bucket] += sign;
        }

        var norm = MathF.Sqrt(vec.Sum(v => v * v));
        if (norm > 0f)
        {
            for (var i = 0; i < vec.Length; i++)
            {
                vec[i] /= norm;
            }
        }

        return vec;
    }

    public static Dictionary<string, float> CreateSparseTerms(string text)
    {
        var tokens = Tokenize(text);
        var map = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        if (tokens.Length == 0)
        {
            return map;
        }

        foreach (var token in tokens)
        {
            map[token] = map.TryGetValue(token, out var count) ? count + 1f : 1f;
        }

        foreach (var key in map.Keys.ToArray())
        {
            map[key] = 1.0f + MathF.Log(map[key]);
        }

        return map;
    }

    public static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0d;
        double dot = 0d;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
        }

        return dot;
    }
}

public sealed record QdrantPointPayload(
    Guid TenantId,
    Guid RevisionId,
    Guid KnowledgeUnitId,
    int RevisionNo,
    string Status,
    string ProductKey,
    string FeatureKey,
    string[] AclGroups,
    string[] StepKeys,
    Guid ApprovedByUserId,
    string SourceUri,
    string LineRange,
    string ChunkExcerpt);

public sealed record QdrantHybridPoint(
    Guid Id,
    float[] DenseVector,
    IReadOnlyDictionary<string, float> SparseTerms,
    QdrantPointPayload Payload);

public sealed record QdrantSearchFilter(
    Guid TenantId,
    string RequiredStatus,
    IReadOnlyCollection<string> UserAclGroups,
    IReadOnlyCollection<string> UnlockedStepKeys);

public sealed record QdrantScoredPoint(
    Guid PointId,
    QdrantPointPayload Payload,
    double Score);

public interface IQdrantHybridIndexClient
{
    Task UpsertAsync(IReadOnlyCollection<QdrantHybridPoint> points, CancellationToken cancellationToken = default);
    Task DeleteByRevisionAsync(Guid tenantId, Guid revisionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QdrantScoredPoint>> SearchDenseAsync(
        float[] queryVector,
        QdrantSearchFilter filter,
        int topK,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QdrantScoredPoint>> SearchSparseAsync(
        IReadOnlyDictionary<string, float> queryTerms,
        QdrantSearchFilter filter,
        int topK,
        CancellationToken cancellationToken = default);
}

public sealed class InMemoryQdrantHybridIndexClient : IQdrantHybridIndexClient
{
    private readonly ConcurrentDictionary<Guid, QdrantHybridPoint> _points = new();

    public Task UpsertAsync(IReadOnlyCollection<QdrantHybridPoint> points, CancellationToken cancellationToken = default)
    {
        foreach (var point in points)
        {
            if (!string.Equals(point.Payload.Status, "PUBLISHED", StringComparison.OrdinalIgnoreCase) ||
                point.Payload.ApprovedByUserId == Guid.Empty)
            {
                throw new InvalidOperationException("Qdrant index rejects non-PUBLISHED or unapproved points.");
            }

            _points[point.Id] = point;
        }

        return Task.CompletedTask;
    }

    public Task DeleteByRevisionAsync(Guid tenantId, Guid revisionId, CancellationToken cancellationToken = default)
    {
        foreach (var entry in _points)
        {
            if (entry.Value.Payload.TenantId == tenantId && entry.Value.Payload.RevisionId == revisionId)
            {
                _points.TryRemove(entry.Key, out _);
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<QdrantScoredPoint>> SearchDenseAsync(
        float[] queryVector,
        QdrantSearchFilter filter,
        int topK,
        CancellationToken cancellationToken = default)
    {
        var results = FilterPoints(filter)
            .Select(p => new QdrantScoredPoint(p.Id, p.Payload, DeterministicVectorizer.CosineSimilarity(queryVector, p.DenseVector)))
            .OrderByDescending(s => s.Score)
            .Take(topK)
            .ToList();

        return Task.FromResult<IReadOnlyList<QdrantScoredPoint>>(results);
    }

    public Task<IReadOnlyList<QdrantScoredPoint>> SearchSparseAsync(
        IReadOnlyDictionary<string, float> queryTerms,
        QdrantSearchFilter filter,
        int topK,
        CancellationToken cancellationToken = default)
    {
        var results = FilterPoints(filter)
            .Select(p =>
            {
                double bm25 = 0d;
                foreach (var kv in queryTerms)
                {
                    if (p.SparseTerms.TryGetValue(kv.Key, out var docWeight))
                    {
                        bm25 += kv.Value * docWeight;
                    }
                }

                return new QdrantScoredPoint(p.Id, p.Payload, bm25);
            })
            .Where(s => s.Score > 0d)
            .OrderByDescending(s => s.Score)
            .Take(topK)
            .ToList();

        return Task.FromResult<IReadOnlyList<QdrantScoredPoint>>(results);
    }

    public IReadOnlyList<QdrantHybridPoint> GetAllPointsForTest(Guid tenantId)
        => _points.Values.Where(p => p.Payload.TenantId == tenantId).ToList();

    public void InjectStalePointForTest(QdrantHybridPoint point)
        => _points[point.Id] = point;

    private IEnumerable<QdrantHybridPoint> FilterPoints(QdrantSearchFilter filter)
    {
        return _points.Values.Where(p =>
            p.Payload.TenantId == filter.TenantId &&
            string.Equals(p.Payload.Status, filter.RequiredStatus, StringComparison.OrdinalIgnoreCase) &&
            (p.Payload.AclGroups.Length == 0 ||
             p.Payload.AclGroups.Any(g => filter.UserAclGroups.Contains(g, StringComparer.OrdinalIgnoreCase))) &&
            (filter.UnlockedStepKeys.Count == 0 ||
             p.Payload.StepKeys.Length == 0 ||
             p.Payload.StepKeys.Any(sk => filter.UnlockedStepKeys.Contains(sk, StringComparer.OrdinalIgnoreCase))));
    }
}

public sealed record HydratedEvidenceChunk(
    Guid RevisionId,
    Guid KnowledgeUnitId,
    int RevisionNo,
    string Title,
    string HydratedText,
    string SourceUri,
    string LineRange,
    bool IsSuperseded,
    double RrfScore);

public sealed record RagRetrievalRequest(
    Guid TenantId,
    IReadOnlyCollection<string> UserAclGroups,
    IReadOnlyCollection<string> UnlockedStepKeys,
    string QueryText,
    int TopK = 5);

public sealed record RagRetrievalResult(
    IReadOnlyList<HydratedEvidenceChunk> HydratedChunks,
    IReadOnlyList<Guid> CandidateRevisionIds,
    IReadOnlyList<Guid> DroppedByPostCheckIds);

public interface IHydratedRagRetriever
{
    Task<RagRetrievalResult> RetrieveAsync(
        RagRetrievalRequest request,
        CancellationToken cancellationToken = default);
}
