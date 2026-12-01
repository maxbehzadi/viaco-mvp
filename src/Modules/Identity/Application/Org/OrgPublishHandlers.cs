using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Domain.Org;
using Viaco.Shared.Outbox;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Application.Org;

public sealed class OrgBatchAlreadyPublishedException(string message) : Exception(message);

public sealed record PublishOrgImportResult(
    Guid PublishedBatchId,
    int AppliedEntities,
    int AppliedRelations);

public sealed record ViacoDemoOrgSeedSummary(
    Guid TenantId,
    int PeopleCount,
    int TeamsCount,
    int ProductsCount,
    int PartnersCount,
    int RelationsCount);

public sealed class PublishOrgImportCommandHandler(
    IOrgDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    OrgRelationGraphValidator graphValidator,
    GetOrgImportDiffQueryHandler diffHandler,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    public async Task<PublishOrgImportResult?> HandleAsync(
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

        if (batch.Status == OrgImportBatchStatus.Published)
        {
            throw new OrgBatchAlreadyPublishedException($"Org import batch '{batchId}' has already been published.");
        }

        var diff = await diffHandler.HandleAsync(batchId, cancellationToken);
        if (diff is not null && diff.ValidationErrors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Org import batch validation failed: {string.Join("; ", diff.ValidationErrors)}");
        }

        var payload = batch.GetPayload();
        var keyToId = await ApplyEntitiesAsync(tenantContext.TenantId, payload.Entities, cancellationToken);
        var appliedRelations = await ApplyRelationsAsync(tenantContext.TenantId, payload.Relations, keyToId, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        batch.MarkPublished(now);

        var envelope = DomainEventEnvelope.Create(
            tenantContext.TenantId,
            "OrgSeedPublished",
            new
            {
                BatchId = batch.Id,
                SourceName = batch.SourceName,
                AppliedEntities = payload.Entities.Count,
                AppliedRelations = appliedRelations,
                PublishedAtUtc = now
            },
            idempotencyKey: $"org-seed-{batch.Id}");

        await dataStore.SaveChangesAsync(cancellationToken);
        await outboxPublisher.EnqueueAsync(envelope, cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return new PublishOrgImportResult(batch.Id, payload.Entities.Count, appliedRelations);
    }

    private async Task<Dictionary<string, Guid>> ApplyEntitiesAsync(
        Guid tenantId,
        IReadOnlyList<StagedOrgEntityDto> entities,
        CancellationToken ct)
    {
        var keyToId = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        foreach (var o in await dataStore.Organizations.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[o.ExternalKey] = o.Id;
        foreach (var d in await dataStore.Departments.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[d.ExternalKey] = d.Id;
        foreach (var t in await dataStore.Teams.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[t.ExternalKey] = t.Id;
        foreach (var p in await dataStore.Products.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[p.ExternalKey] = p.Id;
        foreach (var pt in await dataStore.Partners.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[pt.ExternalKey] = pt.Id;
        foreach (var person in await dataStore.People.Where(x => x.TenantId == tenantId).ToListAsync(ct))
            keyToId[person.ExternalKey] = person.Id;

        foreach (var dto in entities)
        {
            var extKey = dto.ExternalKey.Trim();
            Guid? parentId = !string.IsNullOrWhiteSpace(dto.ParentExternalKey) &&
                             keyToId.TryGetValue(dto.ParentExternalKey.Trim(), out var pid)
                ? pid
                : null;

            switch (dto.EntityType.Trim().ToLowerInvariant())
            {
                case "organization":
                {
                    var existing = await dataStore.Organizations.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    if (existing is null)
                    {
                        var created = new Organization(Guid.NewGuid(), tenantId, extKey, dto.Name, dto.Metadata);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateName(dto.Name);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                case "department":
                {
                    var existing = await dataStore.Departments.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    if (existing is null)
                    {
                        var created = new Department(Guid.NewGuid(), tenantId, extKey, dto.Name, parentId);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateName(dto.Name);
                        existing.AssignOrganization(parentId);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                case "team":
                {
                    var existing = await dataStore.Teams.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    if (existing is null)
                    {
                        var created = new Team(Guid.NewGuid(), tenantId, extKey, dto.Name, parentId);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateName(dto.Name);
                        existing.AssignDepartment(parentId);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                case "product":
                {
                    var existing = await dataStore.Products.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    if (existing is null)
                    {
                        var created = new Product(Guid.NewGuid(), tenantId, extKey, dto.Name, dto.Metadata);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateName(dto.Name);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                case "partner":
                {
                    var existing = await dataStore.Partners.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    if (existing is null)
                    {
                        var created = new Partner(Guid.NewGuid(), tenantId, extKey, dto.Name, dto.Metadata);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateName(dto.Name);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                case "person":
                {
                    var existing = await dataStore.People.FirstOrDefaultAsync(
                        x => x.TenantId == tenantId && x.ExternalKey == extKey, ct);
                    var email = dto.Email ?? $"{extKey}@viaco.local";
                    var role = dto.Role ?? ViacoRoles.Engineer;
                    if (existing is null)
                    {
                        var created = new Person(Guid.NewGuid(), tenantId, extKey, dto.Name, email, role, dto.Location);
                        dataStore.AddEntity(created);
                        keyToId[extKey] = created.Id;
                    }
                    else
                    {
                        existing.UpdateProfile(dto.Name, email, role, dto.Location);
                        keyToId[extKey] = existing.Id;
                    }
                    break;
                }
                default:
                    throw new ArgumentException($"Unsupported org entity type '{dto.EntityType}'.");
            }
        }

        return keyToId;
    }

    private async Task<int> ApplyRelationsAsync(
        Guid tenantId,
        IReadOnlyList<StagedOrgRelationDto> relations,
        Dictionary<string, Guid> keyToId,
        CancellationToken ct)
    {
        var existing = await dataStore.OrgRelations.Where(r => r.TenantId == tenantId).ToListAsync(ct);
        var count = 0;

        foreach (var dto in relations)
        {
            if (!keyToId.TryGetValue(dto.SourceExternalKey.Trim(), out var srcId) ||
                !keyToId.TryGetValue(dto.TargetExternalKey.Trim(), out var tgtId))
            {
                throw new InvalidOperationException(
                    $"Cannot resolve relation endpoints '{dto.SourceExternalKey}' -> '{dto.TargetExternalKey}'.");
            }

            var relationType = OrgRelationTypeParser.ParseStrict(dto.RelationType);
            var candidate = new OrgRelation(
                Guid.NewGuid(),
                tenantId,
                relationType,
                srcId,
                tgtId,
                dto.ValidFromUtc,
                dto.ValidToUtc,
                dto.EvidenceSource);

            graphValidator.ValidateAcyclicReportsTo(existing, candidate);
            existing.Add(candidate);
            dataStore.AddEntity(candidate);
            count++;
        }

        return count;
    }
}

public sealed class ViacoDemoOrgSeeder(
    IOrgDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IOutboxPublisher outboxPublisher,
    OutboxDbContext outboxDb)
{
    public async Task<ViacoDemoOrgSeedSummary> SeedDemoAsync(CancellationToken cancellationToken = default)
    {
        guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);
        var tenantId = tenantContext.TenantId;

        if (await dataStore.Organizations.AnyAsync(o => o.TenantId == tenantId && o.ExternalKey == "org-viaco", cancellationToken))
        {
            return new ViacoDemoOrgSeedSummary(
                tenantId,
                await dataStore.People.CountAsync(x => x.TenantId == tenantId, cancellationToken),
                await dataStore.Teams.CountAsync(x => x.TenantId == tenantId, cancellationToken),
                await dataStore.Products.CountAsync(x => x.TenantId == tenantId, cancellationToken),
                await dataStore.Partners.CountAsync(x => x.TenantId == tenantId, cancellationToken),
                await dataStore.OrgRelations.CountAsync(x => x.TenantId == tenantId, cancellationToken));
        }

        var org = new Organization(Guid.NewGuid(), tenantId, "org-viaco", "VIACO GmbH", "Enterprise Knowledge & Onboarding");
        var dept = new Department(Guid.NewGuid(), tenantId, "dept-engineering", "Engineering", org.Id);
        var teamPlatform = new Team(Guid.NewGuid(), tenantId, "team-platform", "Platform Core", dept.Id);
        var teamAi = new Team(Guid.NewGuid(), tenantId, "team-ai", "AI & Retrieval Systems", dept.Id);

        var prodPlatform = new Product(Guid.NewGuid(), tenantId, "prod-viaco-platform", "VIACO Platform", "Modular Onboarding & Knowledge System");
        var prodMentor = new Product(Guid.NewGuid(), tenantId, "prod-viaco-ai", "VIACO AI Mentor", "ACL-Enforced RAG Assistant");

        var partnerCloud = new Partner(Guid.NewGuid(), tenantId, "partner-eu-cloud", "EU Sovereign Cloud", "GDPR Hosting Partner");
        var partnerStt = new Partner(Guid.NewGuid(), tenantId, "partner-stt", "EU Speech-to-Text", "Voice Transcription Partner");

        var michael = new Person(Guid.NewGuid(), tenantId, "person-michael-gruber", "Michael Gruber", "michael.gruber@viaco.local", ViacoRoles.PeopleManager, "Wien");
        var alex = new Person(Guid.NewGuid(), tenantId, "person-alex-gruber", "Alex Gruber", "alex.gruber@viaco.local", ViacoRoles.Engineer, "Wien");
        var max = new Person(Guid.NewGuid(), tenantId, "person-max-behzadi", "Max Behzadi", "max.behzadi@viaco.local", ViacoRoles.NewHire, "Wien");

        // Unknown historical dates remain null rather than unverified mock dates treated as canonical fact
        var relations = new[]
        {
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.MANAGES, michael.Id, teamPlatform.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.OWNS, teamPlatform.Id, prodPlatform.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.OWNS, teamAi.Id, prodMentor.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.MEMBER_OF, alex.Id, teamPlatform.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.MEMBER_OF, max.Id, teamPlatform.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, max.Id, michael.Id, null, null, "viaco-demo-seed"),
            new OrgRelation(Guid.NewGuid(), tenantId, OrgRelationType.REPORTS_TO, alex.Id, michael.Id, null, null, "viaco-demo-seed")
        };

        dataStore.AddEntity(org);
        dataStore.AddEntity(dept);
        dataStore.AddEntity(teamPlatform);
        dataStore.AddEntity(teamAi);
        dataStore.AddEntity(prodPlatform);
        dataStore.AddEntity(prodMentor);
        dataStore.AddEntity(partnerCloud);
        dataStore.AddEntity(partnerStt);
        dataStore.AddEntity(michael);
        dataStore.AddEntity(alex);
        dataStore.AddEntity(max);
        dataStore.AddEntity(new OrgMembership(Guid.NewGuid(), tenantId, alex.Id, teamPlatform.Id, "Senior Engineer", null, null));
        dataStore.AddEntity(new OrgMembership(Guid.NewGuid(), tenantId, max.Id, teamPlatform.Id, "Software Engineer (Onboarding)", null, null));

        foreach (var relation in relations)
        {
            dataStore.AddEntity(relation);
        }

        await dataStore.SaveChangesAsync(cancellationToken);

        var envelope = DomainEventEnvelope.Create(
            tenantId,
            "OrgSeedPublished",
            new { Source = "viaco-demo-seed", People = 3, Teams = 2, Products = 2, Partners = 2 },
            idempotencyKey: $"demo-seed-{tenantId}");
        await outboxPublisher.EnqueueAsync(envelope, cancellationToken);
        await outboxDb.SaveChangesAsync(cancellationToken);

        return new ViacoDemoOrgSeedSummary(tenantId, 3, 2, 2, 2, relations.Length);
    }
}
