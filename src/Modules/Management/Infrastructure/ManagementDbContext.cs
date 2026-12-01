using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Management.Application.Onboardings;
using Viaco.Modules.Management.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Infrastructure;

public sealed class ManagementDbContext(
    DbContextOptions<ManagementDbContext> options,
    ITenantContext tenantContext) : DbContext(options), IManagementDataStore
{
    public DbSet<AccessGrant> AccessGrants => Set<AccessGrant>();

    IQueryable<AccessGrant> IManagementDataStore.AccessGrants => AccessGrants;

    public void AddEntity<TEntity>(TEntity entity) where TEntity : class => Add(entity);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("management");

        modelBuilder.Entity<AccessGrant>(entity =>
        {
            entity.ToTable("access_grants");
            entity.HasKey(g => g.Id);
            entity.Property(g => g.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(g => g.AclGroup).HasMaxLength(120).IsRequired();
            entity.Property(g => g.ScopeDescription).HasMaxLength(200).IsRequired();
            entity.HasIndex(g => new { g.TenantId, g.UserId, g.AclGroup });
            entity.HasQueryFilter(g => g.TenantId == tenantContext.TenantId);
        });
    }
}
