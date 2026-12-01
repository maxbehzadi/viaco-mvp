using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Viaco.Shared.Outbox;

namespace Viaco.Api.Tests;

public sealed class OutboxWorkerTests
{
    private static OutboxDbContext CreateOutboxDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<OutboxDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new OutboxDbContext(options);
    }

    [Fact]
    public async Task Enqueue_PersistsOutboxMessageWithDomainEventEnvelopeInPendingState()
    {
        var dbName = $"outbox-enqueue-{Guid.NewGuid()}";
        await using var db = CreateOutboxDb(dbName);
        var publisher = new EfCoreOutboxPublisher(db);
        var tenantId = Guid.NewGuid();
        var envelope = DomainEventEnvelope.Create(
            tenantId,
            "OrgSeedPublished",
            new { BatchId = Guid.NewGuid(), Count = 4 },
            idempotencyKey: $"org-seed-{Guid.NewGuid()}");

        await publisher.EnqueueAsync(envelope);
        await db.SaveChangesAsync();

        var saved = await db.OutboxEvents.SingleAsync();
        saved.TenantId.Should().Be(tenantId);
        saved.EventType.Should().Be("OrgSeedPublished");
        saved.Status.Should().Be(OutboxStatus.Pending);
        saved.AttemptCount.Should().Be(0);
        saved.PayloadJson.Should().Contain("\"count\":4");
    }

    [Fact]
    public async Task HostDiContainer_ResolvesOutboxPublisherAndProcessorCleanly()
    {
        await using var factory = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>();
        using var scope = factory.Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IOutboxPublisher>();
        var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();

        publisher.Should().NotBeNull();
        processor.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessPendingBatch_IsIdempotentPerConsumerAndMessage()
    {
        var dbName = $"outbox-idempotent-{Guid.NewGuid()}";
        await using var db = CreateOutboxDb(dbName);
        var consumer = new RecordingConsumer("test-consumer", ["KnowledgeRevisionPublished"]);
        var processor = new OutboxProcessor(db, [consumer], NullLogger<OutboxProcessor>.Instance);

        var tenantId = Guid.NewGuid();
        var message = OutboxMessage.FromEnvelope(
            DomainEventEnvelope.Create(tenantId, "KnowledgeRevisionPublished", new { RevisionNo = 1 }, "idem-1"),
            DateTimeOffset.UtcNow);
        db.OutboxEvents.Add(message);
        await db.SaveChangesAsync();

        var processedCount = await processor.ProcessBatchAsync(DateTimeOffset.UtcNow);
        processedCount.Should().Be(1);
        consumer.HandledIds.Should().ContainSingle().Which.Should().Be(message.Id);

        // Simulate accidental status reset / redelivery; consumer idempotency log prevents duplicate side effects.
        message.RequeueForTest();
        await db.SaveChangesAsync();

        await processor.ProcessBatchAsync(DateTimeOffset.UtcNow.AddSeconds(1));
        consumer.HandledIds.Should().HaveCount(1);
        message.Status.Should().Be(OutboxStatus.Completed);
    }

    [Fact]
    public async Task ProcessPendingBatch_AppliesExponentialBackoffThenDeadLettersAfterMaxAttempts()
    {
        var dbName = $"outbox-retry-dlq-{Guid.NewGuid()}";
        await using var db = CreateOutboxDb(dbName);
        var failingConsumer = new FailingConsumer("failing-consumer", ["SourceDeleted"]);
        var processor = new OutboxProcessor(
            db,
            [failingConsumer],
            NullLogger<OutboxProcessor>.Instance,
            maxAttempts: 3);

        var start = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var message = OutboxMessage.FromEnvelope(
            DomainEventEnvelope.Create(Guid.NewGuid(), "SourceDeleted", new { SourceId = "src-1" }, "idem-dlq"),
            start);
        db.OutboxEvents.Add(message);
        await db.SaveChangesAsync();

        // Attempt 1 -> Retryable, backoff 2^1 = 2s
        await processor.ProcessBatchAsync(start);
        message.Status.Should().Be(OutboxStatus.Retryable);
        message.AttemptCount.Should().Be(1);
        message.NextRetryAtUtc.Should().Be(start.AddSeconds(2));

        // Before NextRetryAtUtc -> skipped
        await processor.ProcessBatchAsync(start.AddSeconds(1));
        message.AttemptCount.Should().Be(1);

        // Attempt 2 -> Retryable, backoff 2^2 = 4s
        await processor.ProcessBatchAsync(start.AddSeconds(2));
        message.Status.Should().Be(OutboxStatus.Retryable);
        message.AttemptCount.Should().Be(2);
        message.NextRetryAtUtc.Should().Be(start.AddSeconds(6));

        // Attempt 3 -> exceeds maxAttempts (3) -> DeadLetter
        await processor.ProcessBatchAsync(start.AddSeconds(6));
        message.Status.Should().Be(OutboxStatus.DeadLetter);
        message.AttemptCount.Should().Be(3);
        message.DeadLetteredAtUtc.Should().NotBeNull();
        message.LastError.Should().Contain("Simulated transient outage");
    }

    private sealed class RecordingConsumer(string name, IReadOnlyCollection<string> eventTypes) : IOutboxConsumer
    {
        public string ConsumerName => name;
        public IReadOnlyCollection<string> SubscribedEventTypes => eventTypes;
        public List<Guid> HandledIds { get; } = [];

        public Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            HandledIds.Add(message.Id);
            return Task.CompletedTask;
        }
    }

    private sealed class FailingConsumer(string name, IReadOnlyCollection<string> eventTypes) : IOutboxConsumer
    {
        public string ConsumerName => name;
        public IReadOnlyCollection<string> SubscribedEventTypes => eventTypes;

        public Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Simulated transient outage");
    }
}
