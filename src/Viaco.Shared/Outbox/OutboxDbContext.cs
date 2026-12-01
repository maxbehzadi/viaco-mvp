using Microsoft.EntityFrameworkCore;

namespace Viaco.Shared.Outbox;

public sealed class OutboxDbContext(DbContextOptions<OutboxDbContext> options) : DbContext(options)
{
    public DbSet<OutboxMessage> OutboxEvents => Set<OutboxMessage>();
    public DbSet<ProcessedOutboxMessage> ProcessedOutboxMessages => Set<ProcessedOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("outbox");

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_events");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(m => m.EventType).HasMaxLength(150).IsRequired();
            entity.Property(m => m.PayloadJson).IsRequired();
            entity.Property(m => m.IdempotencyKey).HasMaxLength(200).IsRequired();
            entity.Property(m => m.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.HasIndex(m => new { m.TenantId, m.IdempotencyKey }).IsUnique();
            entity.HasIndex(m => new { m.Status, m.NextRetryAtUtc });
        });

        modelBuilder.Entity<ProcessedOutboxMessage>(entity =>
        {
            entity.ToTable("processed_outbox_messages");
            entity.HasKey(p => new { p.MessageId, p.ConsumerName });
            entity.Property(p => p.ConsumerName).HasMaxLength(150).IsRequired();
        });
    }
}

public sealed class EfCoreOutboxPublisher(OutboxDbContext dbContext) : IOutboxPublisher
{
    public async Task EnqueueAsync(DomainEventEnvelope envelope, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.OutboxEvents
            .FirstOrDefaultAsync(
                m => m.TenantId == envelope.TenantId && m.IdempotencyKey == envelope.IdempotencyKey,
                cancellationToken);

        if (existing is not null)
        {
            return;
        }

        dbContext.OutboxEvents.Add(OutboxMessage.FromEnvelope(envelope));
    }
}
