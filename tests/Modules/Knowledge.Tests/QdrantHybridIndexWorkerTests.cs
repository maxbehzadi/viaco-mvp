using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Viaco.Modules.Knowledge.Infrastructure.Rag;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Outbox;
using Viaco.Shared.Rag;

namespace Viaco.Modules.Knowledge.Tests;

public sealed class QdrantHybridIndexWorkerTests
{
    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    [Fact]
    public void DeterministicPointId_IsStablePerTenantRevisionAndChunk()
    {
        var tenantId = Guid.NewGuid();
        var revId = Guid.NewGuid();

        var id1 = QdrantPointIdGenerator.CreateDeterministic(tenantId, revId, 0);
        var id2 = QdrantPointIdGenerator.CreateDeterministic(tenantId, revId, 0);
        var idChunk1 = QdrantPointIdGenerator.CreateDeterministic(tenantId, revId, 1);

        id1.Should().Be(id2);
        id1.Should().NotBe(idChunk1);
    }

    [Fact]
    public async Task OutboxConsumer_IndexesApprovedPublishedRevisionWithDenseAndSparseVectors_AndPurgesOnSourceDeleted()
    {
        var tenantId = Guid.NewGuid();
        var revisionId = Guid.NewGuid();
        var unitId = Guid.NewGuid();
        var approverId = Guid.NewGuid();

        var qdrant = new InMemoryQdrantHybridIndexClient();
        var readStore = Substitute.For<IPublishedKnowledgeReadStore>();
        readStore.GetRevisionAsync(tenantId, revisionId, Arg.Any<CancellationToken>())
            .Returns(new KnowledgeRevisionDto(
                revisionId, tenantId, unitId, 1, "Redis Pool Tuning",
                "Redis timeout under load", "Pool too small", "Set maxPoolSize to 64",
                "prod-viaco-platform", "feat-checkout", ["team:platform"], ["step-6-technical"],
                Guid.NewGuid(), approverId, "PUBLISHED", null, "capture://1", "L1-L20", DateTimeOffset.UtcNow));

        var consumer = new QdrantHybridIndexOutboxConsumer(qdrant, readStore);
        await using var outboxDb = CreateOutboxDb($"qdrant-outbox-{Guid.NewGuid()}");
        var processor = new OutboxProcessor(outboxDb, [consumer], NullLogger<OutboxProcessor>.Instance);

        var pubEvt = new KnowledgeRevisionPublishedEvent(
            revisionId, tenantId, unitId, 1, "Redis Pool Tuning",
            "Problem: Redis timeout under load. Lösung: Set maxPoolSize to 64",
            "prod-viaco-platform", "feat-checkout", ["team:platform"], ["step-6-technical"],
            approverId, null, "capture://1", "L1-L20", DateTimeOffset.UtcNow);

        var envelope = DomainEventEnvelope.Create(tenantId, "KnowledgeRevisionPublished", pubEvt, "idx-1");
        outboxDb.OutboxEvents.Add(OutboxMessage.FromEnvelope(envelope, DateTimeOffset.UtcNow));
        await outboxDb.SaveChangesAsync();

        await processor.ProcessBatchAsync(DateTimeOffset.UtcNow);

        var points = qdrant.GetAllPointsForTest(tenantId);
        points.Should().HaveCount(1);
        var point = points[0];
        point.Id.Should().Be(QdrantPointIdGenerator.CreateDeterministic(tenantId, revisionId, 0));
        point.DenseVector.Should().NotBeEmpty();
        point.SparseTerms.Should().ContainKey("redis");
        point.Payload.Status.Should().Be("PUBLISHED");
        point.Payload.ApprovedByUserId.Should().Be(approverId);
        point.Payload.AclGroups.Should().Contain("team:platform");

        // Now enqueue SourceDeleted tombstone -> point must be purged
        var delEvt = new SourceDeletedEvent(tenantId, revisionId, "GDPR erasure", DateTimeOffset.UtcNow);
        outboxDb.OutboxEvents.Add(OutboxMessage.FromEnvelope(
            DomainEventEnvelope.Create(tenantId, "SourceDeleted", delEvt, "del-1"), DateTimeOffset.UtcNow));
        await outboxDb.SaveChangesAsync();

        await processor.ProcessBatchAsync(DateTimeOffset.UtcNow);
        qdrant.GetAllPointsForTest(tenantId).Should().BeEmpty();
    }

    [Fact]
    public async Task OutboxConsumer_RefusesToIndexUnapprovedOrDraftRevision_AndOutboxDeadLettersOnPersistentError()
    {
        var tenantId = Guid.NewGuid();
        var draftRevId = Guid.NewGuid();
        var qdrant = new InMemoryQdrantHybridIndexClient();
        var readStore = Substitute.For<IPublishedKnowledgeReadStore>();
        readStore.GetRevisionAsync(tenantId, draftRevId, Arg.Any<CancellationToken>())
            .Returns(new KnowledgeRevisionDto(
                draftRevId, tenantId, Guid.NewGuid(), 1, "Unapproved Draft",
                "Draft problem", null, "Draft solution",
                "prod-viaco-platform", "feat", ["team:platform"], ["step-6-technical"],
                Guid.NewGuid(), Guid.Empty, "DRAFT", null, "capture://2", "L1-L5", DateTimeOffset.UtcNow));

        var consumer = new QdrantHybridIndexOutboxConsumer(qdrant, readStore);
        await using var outboxDb = CreateOutboxDb($"qdrant-refuse-{Guid.NewGuid()}");
        var processor = new OutboxProcessor(outboxDb, [consumer], NullLogger<OutboxProcessor>.Instance, maxAttempts: 2);

        var pubEvt = new KnowledgeRevisionPublishedEvent(
            draftRevId, tenantId, Guid.NewGuid(), 1, "Unapproved Draft",
            "Draft content", "prod-viaco-platform", "feat", ["team:platform"], ["step-6-technical"],
            Guid.Empty, null, "capture://2", "L1-L5", DateTimeOffset.UtcNow);

        var msg = OutboxMessage.FromEnvelope(
            DomainEventEnvelope.Create(tenantId, "KnowledgeRevisionPublished", pubEvt, "idx-draft"),
            DateTimeOffset.UtcNow);
        outboxDb.OutboxEvents.Add(msg);
        await outboxDb.SaveChangesAsync();

        await processor.ProcessBatchAsync(DateTimeOffset.UtcNow);
        qdrant.GetAllPointsForTest(tenantId).Should().BeEmpty();
        msg.Status.Should().Be(OutboxStatus.Retryable);

        await processor.ProcessBatchAsync(DateTimeOffset.UtcNow.AddSeconds(10));
        msg.Status.Should().Be(OutboxStatus.DeadLetter);
    }
}
