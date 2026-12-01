using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Viaco.Modules.Identity.Domain;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Infrastructure;

public sealed class IdentityDbContext(
    DbContextOptions<IdentityDbContext> options,
    ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();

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
    }
}
