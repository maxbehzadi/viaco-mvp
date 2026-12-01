using Viaco.Modules.Management.Domain;

namespace Viaco.Modules.Management.Application.Onboardings;

public interface IManagementDataStore
{
    IQueryable<AccessGrant> AccessGrants { get; }

    void AddEntity<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
