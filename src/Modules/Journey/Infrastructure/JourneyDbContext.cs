using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Infrastructure;

public sealed class JourneyDbContext(
    DbContextOptions<JourneyDbContext> options,
    ITenantContext tenantContext) : DbContext(options), IJourneyDataStore
{
    public DbSet<JourneyTemplate> JourneyTemplates => Set<JourneyTemplate>();
    public DbSet<JourneyStep> JourneySteps => Set<JourneyStep>();
    public DbSet<JourneyStepContentBinding> StepContentBindings => Set<JourneyStepContentBinding>();
    public DbSet<JourneyAssignment> JourneyAssignments => Set<JourneyAssignment>();
    public DbSet<ProgressEvent> ProgressEvents => Set<ProgressEvent>();
    public DbSet<MentorContextRevocation> MentorContextRevocations => Set<MentorContextRevocation>();
    public DbSet<RetrievalAuditLog> RetrievalAuditLogs => Set<RetrievalAuditLog>();

    IQueryable<JourneyTemplate> IJourneyDataStore.JourneyTemplates => JourneyTemplates;
    IQueryable<JourneyStep> IJourneyDataStore.JourneySteps => JourneySteps;
    IQueryable<JourneyStepContentBinding> IJourneyDataStore.StepContentBindings => StepContentBindings;
    IQueryable<JourneyAssignment> IJourneyDataStore.JourneyAssignments => JourneyAssignments;
    IQueryable<ProgressEvent> IJourneyDataStore.ProgressEvents => ProgressEvents;
    IQueryable<MentorContextRevocation> IJourneyDataStore.MentorContextRevocations => MentorContextRevocations;
    IQueryable<RetrievalAuditLog> IJourneyDataStore.RetrievalAuditLogs => RetrievalAuditLogs;

    public void AddEntity<TEntity>(TEntity entity) where TEntity : class => Add(entity);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("journey");

        modelBuilder.Entity<JourneyTemplate>(entity =>
        {
            entity.ToTable("journey_templates");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(t => t.RoleKey).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
            entity.HasMany(t => t.Steps).WithOne().HasForeignKey(s => s.TemplateId);
            entity.HasIndex(t => new { t.TenantId, t.RoleKey, t.VersionNo }).IsUnique();
            entity.HasQueryFilter(t => t.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<JourneyStep>(entity =>
        {
            entity.ToTable("journey_steps");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(s => s.StepKey).HasMaxLength(80).IsRequired();
            entity.Property(s => s.Title).HasMaxLength(160).IsRequired();
            entity.HasIndex(s => new { s.TenantId, s.TemplateId, s.OrderIndex }).IsUnique();
            entity.HasQueryFilter(s => s.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<JourneyStepContentBinding>(entity =>
        {
            entity.ToTable("journey_step_content_bindings");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.HasIndex(b => new { b.TenantId, b.JourneyStepId, b.KnowledgeRevisionId }).IsUnique();
            entity.HasQueryFilter(b => b.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<JourneyAssignment>(entity =>
        {
            entity.ToTable("journey_assignments");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(a => a.EmployeeName).HasMaxLength(200).IsRequired();
            entity.Property(a => a.RoleKey).HasMaxLength(100).IsRequired();
            entity.HasIndex(a => new { a.TenantId, a.EmployeeUserId }).IsUnique();
            entity.HasQueryFilter(a => a.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<ProgressEvent>(entity =>
        {
            entity.ToTable("progress_events");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.StepKey).HasMaxLength(80).IsRequired();
            entity.Property(e => e.EventType).HasMaxLength(64).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.AssignmentId, e.StepKey, e.EventType }).IsUnique();
            entity.HasQueryFilter(e => e.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<MentorContextRevocation>(entity =>
        {
            entity.ToTable("mentor_context_revocations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.HasQueryFilter(r => r.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<RetrievalAuditLog>(entity =>
        {
            entity.ToTable("retrieval_audit");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(a => a.StepKey).HasMaxLength(80).IsRequired();
            entity.Property(a => a.QueryHash).HasMaxLength(64).IsRequired();
            entity.HasQueryFilter(a => a.TenantId == tenantContext.TenantId);
        });
    }
}
