using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Viaco.Modules.Identity.Application.Org;
using Viaco.Modules.Identity.Domain;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Infrastructure;

public sealed class IdentityDbContext(
    DbContextOptions<IdentityDbContext> options,
    ITenantContext tenantContext) : DbContext(options), IOrgDataStore
{
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<OrgMembership> OrgMemberships => Set<OrgMembership>();
    public DbSet<OrgRelation> OrgRelations => Set<OrgRelation>();
    public DbSet<OrgImportBatch> OrgImportBatches => Set<OrgImportBatch>();

    IQueryable<TenantUser> IOrgDataStore.TenantUsers => TenantUsers;
    IQueryable<Organization> IOrgDataStore.Organizations => Organizations;
    IQueryable<Department> IOrgDataStore.Departments => Departments;
    IQueryable<Team> IOrgDataStore.Teams => Teams;
    IQueryable<Product> IOrgDataStore.Products => Products;
    IQueryable<Partner> IOrgDataStore.Partners => Partners;
    IQueryable<Person> IOrgDataStore.People => People;
    IQueryable<OrgMembership> IOrgDataStore.OrgMemberships => OrgMemberships;
    IQueryable<OrgRelation> IOrgDataStore.OrgRelations => OrgRelations;
    IQueryable<OrgImportBatch> IOrgDataStore.OrgImportBatches => OrgImportBatches;

    public void AddEntity<TEntity>(TEntity entity) where TEntity : class => Add(entity);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");

        var stringListComparer = new ValueComparer<List<string>>(
            (left, right) => (left ?? new List<string>()).SequenceEqual(right ?? new List<string>()),
            list => list.Aggregate(0, (acc, item) => HashCode.Combine(acc, item.GetHashCode(StringComparison.OrdinalIgnoreCase))),
            list => list.ToList());

        modelBuilder.Entity<TenantUser>(entity =>
        {
            entity.ToTable("tenant_users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.Property(u => u.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(64).IsRequired();
            entity.Property(u => u.AclGroups)
                .HasConversion(
                    groups => JsonSerializer.Serialize(groups, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(stringListComparer);

            entity.HasIndex(u => new { u.TenantId, u.Email }).IsUnique();
            entity.HasQueryFilter(u => u.TenantId == tenantContext.TenantId);
        });

        ConfigureOrgEntity<Organization>(modelBuilder, "organizations");
        ConfigureOrgEntity<Department>(modelBuilder, "departments");
        ConfigureOrgEntity<Team>(modelBuilder, "teams");
        ConfigureOrgEntity<Product>(modelBuilder, "products");
        ConfigureOrgEntity<Partner>(modelBuilder, "partners");
        ConfigureOrgEntity<Person>(modelBuilder, "people");

        modelBuilder.Entity<Person>(entity =>
        {
            entity.Property(p => p.Email).HasMaxLength(256).IsRequired();
            entity.Property(p => p.Role).HasMaxLength(100).IsRequired();
            entity.Property(p => p.Location).HasMaxLength(150);
        });

        modelBuilder.Entity<OrgMembership>(entity =>
        {
            entity.ToTable("org_memberships");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(m => m.RoleTitle).HasMaxLength(150).IsRequired();
            entity.HasIndex(m => new { m.TenantId, m.PersonId, m.TeamId });
            entity.HasQueryFilter(m => m.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<OrgRelation>(entity =>
        {
            entity.ToTable("org_relations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(r => r.RelationType).HasConversion<string>().HasMaxLength(64).IsRequired();
            entity.Property(r => r.EvidenceSource).HasMaxLength(200).IsRequired();
            entity.HasIndex(r => new { r.TenantId, r.RelationType, r.SourceEntityId, r.TargetEntityId });
            entity.HasQueryFilter(r => r.TenantId == tenantContext.TenantId);
        });

        modelBuilder.Entity<OrgImportBatch>(entity =>
        {
            entity.ToTable("org_import_batches");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(b => b.SourceName).HasMaxLength(160).IsRequired();
            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(b => b.PayloadJson).IsRequired();
            entity.HasQueryFilter(b => b.TenantId == tenantContext.TenantId);
        });
    }

    private void ConfigureOrgEntity<TEntity>(ModelBuilder modelBuilder, string tableName)
        where TEntity : OrgEntityBase
    {
        modelBuilder.Entity<TEntity>(entity =>
        {
            entity.ToTable(tableName);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.ExternalKey).HasMaxLength(160).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.ExternalKey }).IsUnique();
            entity.HasQueryFilter(e => e.TenantId == tenantContext.TenantId);
        });
    }
}
