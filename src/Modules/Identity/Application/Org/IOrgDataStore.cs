using Viaco.Modules.Identity.Domain;
using Viaco.Modules.Identity.Domain.Org;

namespace Viaco.Modules.Identity.Application.Org;

public interface IOrgDataStore
{
    IQueryable<TenantUser> TenantUsers { get; }
    IQueryable<Organization> Organizations { get; }
    IQueryable<Department> Departments { get; }
    IQueryable<Team> Teams { get; }
    IQueryable<Product> Products { get; }
    IQueryable<Partner> Partners { get; }
    IQueryable<Person> People { get; }
    IQueryable<OrgMembership> OrgMemberships { get; }
    IQueryable<OrgRelation> OrgRelations { get; }
    IQueryable<OrgImportBatch> OrgImportBatches { get; }

    void AddEntity<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
