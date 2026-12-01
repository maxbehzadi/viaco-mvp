using Viaco.Modules.Journey.Domain;

namespace Viaco.Modules.Journey.Application.Templates;

public interface IJourneyDataStore
{
    IQueryable<JourneyTemplate> JourneyTemplates { get; }
    IQueryable<JourneyStep> JourneySteps { get; }
    IQueryable<JourneyStepContentBinding> StepContentBindings { get; }
    IQueryable<JourneyAssignment> JourneyAssignments { get; }
    IQueryable<ProgressEvent> ProgressEvents { get; }
    IQueryable<MentorContextRevocation> MentorContextRevocations { get; }
    IQueryable<RetrievalAuditLog> RetrievalAuditLogs { get; }

    void AddEntity<TEntity>(TEntity entity) where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
