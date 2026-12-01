using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Knowledge.Application.Rag;
using Viaco.Modules.Knowledge.Application.Review;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Shared.Rag;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class AclPrePostFilterRetrievalTests
{
    private static KnowledgeDbContext CreateDb(string dbName, ITenantContext tenantCtx)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new KnowledgeDbContext(options, tenantCtx);
    }

    [Fact]
    public async Task Retrieve_EnforcesStage1PreFilterAndStage2PostCheckAndRrfMerge()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var approverId = Guid.NewGuid();
        var tenantCtx = new MutableTenantContext();
        tenantCtx.Set(new TenantContextSnapshot(true, tenantA, approverId, ViacoRoles.PeopleManager, new HashSet<string>(["team:platform", "repo:secrets"])));

        await using var db = CreateDb($"rag-retrieval-{Guid.NewGuid()}", tenantCtx);

        // Revision 1: Authorized for user in step-6-technical
        var revAuthorized = new KnowledgeRevision(
            Guid.NewGuid(), tenantA, Guid.NewGuid(), 1, "Redis Pool Deadlock",
            "Redis checkout timeout", "Pool exhausted", "Increase maxPoolSize to 64",
            "prod-viaco-platform", "feat-checkout", ["team:platform"], ["step-6-technical"],
            authorId, approverId, null, "capture://1", "L1-L25", DateTimeOffset.UtcNow);

        // Revision 2: Restricted to repo:secrets (user lacks this group)
        var revSecret = new KnowledgeRevision(
            Guid.NewGuid(), tenantA, Guid.NewGuid(), 1, "Secret Key Rotation",
            "Redis secret rotation", null, "Rotate KMS key",
            "prod-viaco-platform", "feat-sec", ["repo:secrets"], ["step-6-technical"],
            authorId, approverId, null, "capture://2", "L1-L10", DateTimeOffset.UtcNow);

        // Revision 3: Revoked in PostgreSQL, but still stale in Qdrant!
        var revStaleRevoked = new KnowledgeRevision(
            Guid.NewGuid(), tenantA, Guid.NewGuid(), 1, "Revoked Legacy Fix",
            "Redis old bug", null, "Deprecated workaround",
            "prod-viaco-platform", "feat-checkout", ["team:platform"], ["step-6-technical"],
            authorId, approverId, null, "capture://3", "L1-L15", DateTimeOffset.UtcNow);
        revStaleRevoked.MarkRevoked();

        // Revision 4: Cross-tenant (Tenant B)
        var revTenantB = new KnowledgeRevision(
            Guid.NewGuid(), tenantB, Guid.NewGuid(), 1, "Tenant B Redis Note",
            "Redis tenant B", null, "Tenant B solution",
            "prod-viaco-platform", "feat-checkout", ["team:platform"], ["step-6-technical"],
            authorId, approverId, null, "capture://4", "L1-L10", DateTimeOffset.UtcNow);

        db.KnowledgeRevisions.AddRange(revAuthorized, revSecret, revStaleRevoked, revTenantB);
        await db.SaveChangesAsync();

        var qdrant = new InMemoryQdrantHybridIndexClient();
        foreach (var rev in new[] { revAuthorized, revSecret, revTenantB })
        {
            var text = $"{rev.Title} {rev.Problem} {rev.Solution}";
            await qdrant.UpsertAsync([
                new QdrantHybridPoint(
                    QdrantPointIdGenerator.CreateDeterministic(rev.TenantId, rev.Id, 0),
                    DeterministicVectorizer.CreateDenseVector(text),
                    DeterministicVectorizer.CreateSparseTerms(text),
                    new QdrantPointPayload(
                        rev.TenantId, rev.Id, rev.KnowledgeUnitId, rev.RevisionNo, "PUBLISHED",
                        rev.ProductKey, rev.FeatureKey, rev.AllowedAclGroups.ToArray(), rev.StepKeys.ToArray(),
                        rev.ApprovedByUserId, rev.SourceUri, rev.LineRange, text))
            ]);
        }

        // Inject stale Qdrant point for revStaleRevoked pretending Qdrant hasn't processed SourceDeleted yet
        var staleText = $"{revStaleRevoked.Title} {revStaleRevoked.Problem} {revStaleRevoked.Solution}";
        qdrant.InjectStalePointForTest(new QdrantHybridPoint(
            QdrantPointIdGenerator.CreateDeterministic(tenantA, revStaleRevoked.Id, 0),
            DeterministicVectorizer.CreateDenseVector(staleText),
            DeterministicVectorizer.CreateSparseTerms(staleText),
            new QdrantPointPayload(
                tenantA, revStaleRevoked.Id, revStaleRevoked.KnowledgeUnitId, 1, "PUBLISHED",
                revStaleRevoked.ProductKey, revStaleRevoked.FeatureKey, ["team:platform"], ["step-6-technical"],
                approverId, revStaleRevoked.SourceUri, revStaleRevoked.LineRange, staleText)));

        var retriever = new HybridAclRetrievalService(qdrant, new PublishedKnowledgeReadStore(db));
        var result = await retriever.RetrieveAsync(new RagRetrievalRequest(
            TenantId: tenantA,
            UserAclGroups: ["team:platform"],
            UnlockedStepKeys: ["step-1-company", "step-6-technical"],
            QueryText: "Redis checkout timeout",
            TopK: 5));

        result.HydratedChunks.Should().ContainSingle();
        result.HydratedChunks[0].RevisionId.Should().Be(revAuthorized.Id);
        result.HydratedChunks[0].RrfScore.Should().BeGreaterThan(0);
        result.DroppedByPostCheckIds.Should().Contain(revStaleRevoked.Id);
        result.HydratedChunks.Should().NotContain(c => c.RevisionId == revSecret.Id || c.RevisionId == revTenantB.Id);
    }

    [Fact]
    public void ReciprocalRankFusion_MergesMultipleRankingsDeterministically()
    {
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();

        var merged = ReciprocalRankFusionMerger.Merge(
            denseRankedIds: [idA, idB],
            sparseRankedIds: [idB, idA],
            exactLookupIds: [idB]);

        merged[0].RevisionId.Should().Be(idB);
        merged[0].Score.Should().BeGreaterThan(merged[1].Score);
    }
}
