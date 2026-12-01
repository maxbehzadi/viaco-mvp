using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Viaco.Shared.Outbox;

public sealed class OutboxProcessor(
    OutboxDbContext dbContext,
    IEnumerable<IOutboxConsumer> consumers,
    ILogger<OutboxProcessor> logger,
    int maxAttempts = 5)
{
    private readonly IReadOnlyList<IOutboxConsumer> _consumers = consumers.ToList();

    public async Task<int> ProcessBatchAsync(
        DateTimeOffset? now = null,
        int batchSize = 50,
        CancellationToken cancellationToken = default)
    {
        var utcNow = now ?? DateTimeOffset.UtcNow;

        var pending = await dbContext.OutboxEvents
            .Where(m => (m.Status == OutboxStatus.Pending || m.Status == OutboxStatus.Retryable) &&
                        m.NextRetryAtUtc <= utcNow)
            .OrderBy(m => m.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        var processedCount = 0;

        foreach (var message in pending)
        {
            var matchingConsumers = _consumers
                .Where(c => c.SubscribedEventTypes.Contains(message.EventType, StringComparer.OrdinalIgnoreCase))
                .ToList();

            try
            {
                foreach (var consumer in matchingConsumers)
                {
                    var alreadyProcessed = await dbContext.ProcessedOutboxMessages
                        .AnyAsync(
                            p => p.MessageId == message.Id && p.ConsumerName == consumer.ConsumerName,
                            cancellationToken);

                    if (alreadyProcessed)
                    {
                        continue;
                    }

                    await consumer.HandleAsync(message, cancellationToken);
                    dbContext.ProcessedOutboxMessages.Add(
                        new ProcessedOutboxMessage(message.Id, consumer.ConsumerName, utcNow));
                }

                message.MarkCompleted(utcNow);
                processedCount++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Outbox dispatch failed for message {MessageId} ({EventType}) on attempt {Attempt}",
                    message.Id,
                    message.EventType,
                    message.AttemptCount + 1);

                message.RecordFailure(ex.Message, utcNow, maxAttempts);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return processedCount;
    }
}
