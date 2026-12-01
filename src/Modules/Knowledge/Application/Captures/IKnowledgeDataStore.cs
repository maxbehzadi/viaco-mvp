using Viaco.Modules.Knowledge.Domain;

namespace Viaco.Modules.Knowledge.Application.Captures;

public interface IKnowledgeDataStore
{
    IQueryable<CaptureSession> CaptureSessions { get; }
    IQueryable<KnowledgeProposal> KnowledgeProposals { get; }

    void AddEntity<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
