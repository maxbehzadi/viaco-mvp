using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Application.Org;

public sealed record StageOrgImportRequest(
    string SourceName,
    IReadOnlyList<StagedOrgEntityDto> Entities,
    IReadOnlyList<StagedOrgRelationDto> Relations);

public sealed class StageOrgImportCommandHandler(
    IOrgDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard)
{
    public async Task<OrgImportBatch> HandleAsync(
        StageOrgImportRequest request,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        if (string.IsNullOrWhiteSpace(request.SourceName))
        {
            throw new ArgumentException("SourceName must be provided.", nameof(request));
        }

        foreach (var entity in request.Entities)
        {
            if (string.IsNullOrWhiteSpace(entity.ExternalKey) || string.IsNullOrWhiteSpace(entity.Name))
            {
                throw new ArgumentException("Every staged org entity must include ExternalKey and Name.");
            }
        }

        var payload = new StagedOrgImportPayload(request.Entities, request.Relations);
        var batch = new OrgImportBatch(
            Guid.NewGuid(),
            tenantContext.TenantId,
            tenantContext.UserId,
            request.SourceName,
            payload,
            DateTimeOffset.UtcNow);

        dataStore.AddEntity(batch);
        await dataStore.SaveChangesAsync(cancellationToken);
        return batch;
    }
}

public sealed class GetOrgImportDiffQueryHandler(
    IOrgDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    OrgRelationGraphValidator graphValidator)
{
    public async Task<OrgImportDiffResult?> HandleAsync(
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);

        var batch = await dataStore.OrgImportBatches
            .FirstOrDefaultAsync(b => b.Id == batchId && b.TenantId == tenantContext.TenantId, cancellationToken);

        if (batch is null)
        {
            return null;
        }

        var payload = batch.GetPayload();
        var existingByKey = await LoadExistingNamesByCompositeKeyAsync(tenantContext.TenantId, cancellationToken);

        var added = new List<OrgImportDiffItem>();
        var updated = new List<OrgImportDiffItem>();
        var unchanged = new List<OrgImportDiffItem>();
        var validationErrors = new List<string>();

        foreach (var item in payload.Entities)
        {
            var key = BuildCompositeKey(item.EntityType, item.ExternalKey);
            if (!existingByKey.TryGetValue(key, out var existing))
            {
                added.Add(new OrgImportDiffItem(item.EntityType, item.ExternalKey, item.Name, null));
            }
            else if (!string.Equals(existing.Name, item.Name.Trim(), StringComparison.Ordinal))
            {
                updated.Add(new OrgImportDiffItem(item.EntityType, item.ExternalKey, item.Name, existing.Name));
            }
            else
            {
                unchanged.Add(new OrgImportDiffItem(item.EntityType, item.ExternalKey, item.Name, existing.Name));
            }
        }

        ValidateStagedRelations(tenantContext.TenantId, payload, existingByKey, validationErrors,
            await dataStore.OrgRelations.Where(r => r.TenantId == tenantContext.TenantId).ToListAsync(cancellationToken));

        return new OrgImportDiffResult(
            batch.Id,
            batch.Status,
            added,
            updated,
            unchanged,
            validationErrors);
    }

    private void ValidateStagedRelations(
        Guid tenantId,
        StagedOrgImportPayload payload,
        Dictionary<string, (Guid Id, string Name)> existingByKey,
        List<string> validationErrors,
        List<OrgRelation> simulatedEdges)
    {
        var keyToId = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in existingByKey)
        {
            var sepIndex = pair.Key.IndexOf('|');
            if (sepIndex >= 0)
            {
                var extKey = pair.Key[(sepIndex + 1)..];
                keyToId[extKey] = pair.Value.Id;
            }
        }

        foreach (var entity in payload.Entities)
        {
            if (!keyToId.ContainsKey(entity.ExternalKey))
            {
                keyToId[entity.ExternalKey] = DeterministicGuid(tenantId, entity.ExternalKey);
            }
        }

        foreach (var rel in payload.Relations)
        {
            try
            {
                var parsedType = OrgRelationTypeParser.ParseStrict(rel.RelationType);
                var sourceId = keyToId.TryGetValue(rel.SourceExternalKey, out var src)
                    ? src
                    : DeterministicGuid(tenantId, rel.SourceExternalKey);
                var targetId = keyToId.TryGetValue(rel.TargetExternalKey, out var tgt)
                    ? tgt
                    : DeterministicGuid(tenantId, rel.TargetExternalKey);

                var candidate = new OrgRelation(
                    Guid.NewGuid(),
                    tenantId,
                    parsedType,
                    sourceId,
                    targetId,
                    rel.ValidFromUtc,
                    rel.ValidToUtc,
                    rel.EvidenceSource);

                graphValidator.ValidateAcyclicReportsTo(simulatedEdges, candidate);
                simulatedEdges.Add(candidate);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                validationErrors.Add(ex.Message);
            }
        }
    }

    private async Task<Dictionary<string, (Guid Id, string Name)>> LoadExistingNamesByCompositeKeyAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, (Guid Id, string Name)>(StringComparer.OrdinalIgnoreCase);

        foreach (var o in await dataStore.Organizations.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Organization", o.ExternalKey)] = (o.Id, o.Name);

        foreach (var d in await dataStore.Departments.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Department", d.ExternalKey)] = (d.Id, d.Name);

        foreach (var t in await dataStore.Teams.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Team", t.ExternalKey)] = (t.Id, t.Name);

        foreach (var p in await dataStore.Products.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Product", p.ExternalKey)] = (p.Id, p.Name);

        foreach (var pt in await dataStore.Partners.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Partner", pt.ExternalKey)] = (pt.Id, pt.Name);

        foreach (var person in await dataStore.People.Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
            result[BuildCompositeKey("Person", person.ExternalKey)] = (person.Id, person.Name);

        return result;
    }

    private static string BuildCompositeKey(string entityType, string externalKey)
        => $"{entityType.Trim()}|{externalKey.Trim()}";

    private static Guid DeterministicGuid(Guid tenantId, string externalKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId}:{externalKey.Trim()}"));
        return new Guid(bytes[..16]);
    }
}
