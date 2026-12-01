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

    IQueryable<JourneyTemplate> IJourneyDataStore.JourneyTemplates => JourneyTemplates;
    IQueryable<JourneyStep> IJourneyDataStore.JourneySteps => JourneySteps;
    IQueryable<JourneyStepContentBinding> IJourneyDataStore.StepContentBindings => StepContentBindings;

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
    }
}
