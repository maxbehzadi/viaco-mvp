using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Journey.Domain;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Application.Templates;

public sealed class CreateDefaultJourneyTemplateHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<JourneyTemplate> HandleAsync(
        string roleKey,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var existingMax = await dataStore.JourneyTemplates
            .Where(t => t.TenantId == tenantContext.TenantId && t.RoleKey == roleKey)
            .Select(t => (int?)t.VersionNo)
            .MaxAsync(cancellationToken);

        var versionNo = (existingMax ?? 0) + 1;
        var template = JourneyTemplate.CreateDefault(tenantContext.TenantId, roleKey, versionNo);

        dataStore.AddEntity(template);
        await dataStore.SaveChangesAsync(cancellationToken);
        return template;
    }
}

public sealed class BindStepToRevisionHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IPublishedKnowledgeReadStore knowledgeReadStore)
{
    public async Task<JourneyStepContentBinding> HandleAsync(
        Guid journeyStepId,
        Guid knowledgeRevisionId,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager, ViacoRoles.SmeReviewer);

        var step = await dataStore.JourneySteps
            .FirstOrDefaultAsync(s => s.Id == journeyStepId && s.TenantId == tenantContext.TenantId, cancellationToken)
            ?? throw new InvalidOperationException($"JourneyStep '{journeyStepId}' not found for tenant.");

        var revision = await knowledgeReadStore.GetRevisionAsync(
            tenantContext.TenantId,
            knowledgeRevisionId,
            cancellationToken);

        if (revision is null ||
            revision.TenantId != tenantContext.TenantId ||
            !string.Equals(revision.Status, "PUBLISHED", StringComparison.OrdinalIgnoreCase) ||
            revision.ApprovedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Only approved PUBLISHED knowledge revisions belonging to the same tenant may be bound to journey steps.");
        }

        var binding = new JourneyStepContentBinding(
            Guid.NewGuid(),
            tenantContext.TenantId,
            step.Id,
            revision.Id,
            DateTimeOffset.UtcNow);

        dataStore.AddEntity(binding);
        await dataStore.SaveChangesAsync(cancellationToken);
        return binding;
    }
}
