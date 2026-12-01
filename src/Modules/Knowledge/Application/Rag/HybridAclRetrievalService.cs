using Viaco.Shared.Knowledge;
using Viaco.Shared.Rag;

namespace Viaco.Modules.Knowledge.Application.Rag;

public sealed record RrfRankedItem(Guid RevisionId, double Score);

public static class ReciprocalRankFusionMerger
{
    public static IReadOnlyList<RrfRankedItem> Merge(
        IReadOnlyList<Guid> denseRankedIds,
        IReadOnlyList<Guid> sparseRankedIds,
        IReadOnlyList<Guid> exactLookupIds,
        int rrfConstant = 60)
    {
        var scores = new Dictionary<Guid, double>();

        Accumulate(denseRankedIds, scores, rrfConstant);
        Accumulate(sparseRankedIds, scores, rrfConstant);
        Accumulate(exactLookupIds, scores, rrfConstant);

        return scores
            .Select(kv => new RrfRankedItem(kv.Key, kv.Value))
            .OrderByDescending(x => x.Score)
            .ToList();
    }

    private static void Accumulate(IReadOnlyList<Guid> rankedIds, Dictionary<Guid, double> scores, int k)
    {
        for (var i = 0; i < rankedIds.Count; i++)
        {
            var id = rankedIds[i];
            var contribution = 1.0d / (k + i + 1);
            scores[id] = scores.TryGetValue(id, out var existing) ? existing + contribution : contribution;
        }
    }
}

public sealed class HybridAclRetrievalService(
    IQdrantHybridIndexClient qdrantClient,
    IPublishedKnowledgeReadStore knowledgeReadStore) : IHydratedRagRetriever
{
    public async Task<RagRetrievalResult> RetrieveAsync(
        RagRetrievalRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId is required for retrieval.", nameof(request));
        }

        // Stage 1: Mandatory pre-retrieval Qdrant tenant + status + ACL + step-scope filter
        var filter = new QdrantSearchFilter(
            TenantId: request.TenantId,
            RequiredStatus: "PUBLISHED",
            UserAclGroups: request.UserAclGroups,
            UnlockedStepKeys: request.UnlockedStepKeys);

        var denseQuery = DeterministicVectorizer.CreateDenseVector(request.QueryText);
        var sparseQuery = DeterministicVectorizer.CreateSparseTerms(request.QueryText);

        var denseHits = await qdrantClient.SearchDenseAsync(denseQuery, filter, request.TopK * 2, cancellationToken);
        var sparseHits = await qdrantClient.SearchSparseAsync(sparseQuery, filter, request.TopK * 2, cancellationToken);

        // Exact SQL ID / keyword lookup within tenant + ACL + unlocked step scope
        var publishedRows = await knowledgeReadStore.GetPublishedRevisionsAsync(
            request.TenantId,
            request.UserAclGroups,
            cancellationToken);

        var queryTokens = DeterministicVectorizer.Tokenize(request.QueryText);
        var exactIds = publishedRows
            .Where(r =>
                (request.UnlockedStepKeys.Count == 0 ||
                 r.StepKeys.Length == 0 ||
                 r.StepKeys.Any(sk => request.UnlockedStepKeys.Contains(sk, StringComparer.OrdinalIgnoreCase))) &&
                (request.QueryText.Contains(r.Id.ToString(), StringComparison.OrdinalIgnoreCase) ||
                 request.QueryText.Contains(r.KnowledgeUnitId.ToString(), StringComparison.OrdinalIgnoreCase) ||
                 queryTokens.Any(tok =>
                     r.Title.Contains(tok, StringComparison.OrdinalIgnoreCase) ||
                     r.Problem.Contains(tok, StringComparison.OrdinalIgnoreCase) ||
                     r.Solution.Contains(tok, StringComparison.OrdinalIgnoreCase))))
            .Select(r => r.Id)
            .ToList();

        var denseIds = denseHits.Select(h => h.Payload.RevisionId).Distinct().ToList();
        var sparseIds = sparseHits.Select(h => h.Payload.RevisionId).Distinct().ToList();

        var merged = ReciprocalRankFusionMerger.Merge(denseIds, sparseIds, exactIds);
        var candidateIds = merged.Select(m => m.RevisionId).ToList();

        // Stage 2: Mandatory post-retrieval PostgreSQL ACL + canonical status re-check before hydrating text
        var verifiedRevisions = await knowledgeReadStore.GetRevisionsByIdsAsync(
            request.TenantId,
            candidateIds,
            request.UserAclGroups,
            cancellationToken);

        var verifiedMap = verifiedRevisions
            .Where(r =>
                r.ApprovedByUserId != Guid.Empty &&
                (string.Equals(r.Status, "PUBLISHED", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(r.Status, "SUPERSEDED", StringComparison.OrdinalIgnoreCase)) &&
                (request.UnlockedStepKeys.Count == 0 ||
                 r.StepKeys.Length == 0 ||
                 r.StepKeys.Any(sk => request.UnlockedStepKeys.Contains(sk, StringComparer.OrdinalIgnoreCase))))
            .ToDictionary(r => r.Id);

        var hydrated = new List<HydratedEvidenceChunk>();
        var dropped = new List<Guid>();

        foreach (var ranked in merged)
        {
            if (!verifiedMap.TryGetValue(ranked.RevisionId, out var rev))
            {
                dropped.Add(ranked.RevisionId);
                continue;
            }

            if (hydrated.Count >= request.TopK)
            {
                continue;
            }

            var hydratedText = $"Title: {rev.Title}\nProblem: {rev.Problem}\n" +
                               (string.IsNullOrWhiteSpace(rev.RootCause) ? string.Empty : $"Cause: {rev.RootCause}\n") +
                               $"Solution: {rev.Solution}";

            hydrated.Add(new HydratedEvidenceChunk(
                RevisionId: rev.Id,
                KnowledgeUnitId: rev.KnowledgeUnitId,
                RevisionNo: rev.RevisionNo,
                Title: rev.Title,
                HydratedText: hydratedText,
                SourceUri: rev.SourceUri,
                LineRange: rev.LineRange,
                IsSuperseded: string.Equals(rev.Status, "SUPERSEDED", StringComparison.OrdinalIgnoreCase),
                RrfScore: ranked.Score));
        }

        return new RagRetrievalResult(hydrated, candidateIds, dropped);
    }
}
