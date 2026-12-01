using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Infrastructure;

public sealed class KnowledgeDbContext(
    DbContextOptions<KnowledgeDbContext> options,
    ITenantContext tenantContext) : DbContext(options), IKnowledgeDataStore
{
    public DbSet<CaptureSession> CaptureSessions => Set<CaptureSession>();
    public DbSet<KnowledgeProposal> KnowledgeProposals => Set<KnowledgeProposal>();
    public DbSet<KnowledgeRevision> KnowledgeRevisions => Set<KnowledgeRevision>();
    public DbSet<KnowledgeEvidence> KnowledgeEvidences => Set<KnowledgeEvidence>();

    IQueryable<CaptureSession> IKnowledgeDataStore.CaptureSessions => CaptureSessions;
    IQueryable<KnowledgeProposal> IKnowledgeDataStore.KnowledgeProposals => KnowledgeProposals;
    IQueryable<KnowledgeRevision> IKnowledgeDataStore.KnowledgeRevisions => KnowledgeRevisions;
    IQueryable<KnowledgeEvidence> IKnowledgeDataStore.KnowledgeEvidences => KnowledgeEvidences;

    public void AddEntity<TEntity>(TEntity entity) where TEntity : class => Add(entity);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("knowledge");

        var stringListComparer = new ValueComparer<List<string>>(
            (left, right) => (left ?? new List<string>()).SequenceEqual(right ?? new List<string>()),
            list => list.Aggregate(0, (acc, item) => HashCode.Combine(acc, item.GetHashCode(StringComparison.OrdinalIgnoreCase))),
            list => list.ToList());

        modelBuilder.Entity<CaptureSession>(entity =>
        {
            entity.ToTable("capture_sessions");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(c => c.Channel).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(c => c.State).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(c => c.IdempotencyKey).HasMaxLength(200).IsRequired();
            entity.Property(c => c.RawText).IsRequired();
            entity.HasIndex(c => new { c.TenantId, c.IdempotencyKey }).IsUnique();
            entity.HasQueryFilter(c => c.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<KnowledgeProposal>(entity =>
        {
            entity.ToTable("knowledge_proposals");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(p => p.State).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(p => p.RiskLevel).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(p => p.AllowedAclGroups)
                .HasConversion(
                    groups => JsonSerializer.Serialize(groups, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(stringListComparer);
            entity.HasIndex(p => new { p.TenantId, p.CaptureSessionId }).IsUnique();
            entity.HasQueryFilter(p => p.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<KnowledgeRevision>(entity =>
        {
            entity.ToTable("knowledge_revisions");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(r => r.Status).HasMaxLength(32).IsRequired();
            entity.Property(r => r.AllowedAclGroups)
                .HasConversion(
                    groups => JsonSerializer.Serialize(groups, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(stringListComparer);
            entity.Property(r => r.StepKeys)
                .HasConversion(
                    keys => JsonSerializer.Serialize(keys, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(stringListComparer);
            entity.HasIndex(r => new { r.TenantId, r.KnowledgeUnitId, r.RevisionNo }).IsUnique();
            entity.HasQueryFilter(r => r.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<KnowledgeEvidence>(entity =>
        {
            entity.ToTable("knowledge_evidence");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.SourceUri).HasMaxLength(300).IsRequired();
            entity.HasQueryFilter(e => e.TenantId == tenantContext.TenantId);
        });
    }
}
