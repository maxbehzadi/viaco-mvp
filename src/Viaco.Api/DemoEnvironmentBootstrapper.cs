using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Application.Auth;
using Viaco.Modules.Identity.Application.Org;
using Viaco.Modules.Journey.Domain;
using Viaco.Modules.Journey.Infrastructure;
using Viaco.Modules.Knowledge.Domain;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Modules.Management.Domain;
using Viaco.Modules.Management.Infrastructure;
using Viaco.Shared.Outbox;
using Viaco.Shared.Rag;
using Viaco.Shared.Tenancy;

namespace Viaco.Api;

public static class DemoEnvironmentBootstrapper
{
    public static async Task SeedDevelopmentDemoAsync(IServiceProvider rootServices)
    {
        using var scope = rootServices.CreateScope();
        var sp = scope.ServiceProvider;

        var tenantId = DemoPersonaDirectory.DefaultViacoTenantId;
        var michaelId = DemoPersonaDirectory.Personas["michael-gruber"].UserId;
        var alexId = DemoPersonaDirectory.Personas["alex-gruber"].UserId;
        var maxId = DemoPersonaDirectory.Personas["max-behzadi"].UserId;
        var lauraId = Guid.Parse("10000000-0000-0000-0000-000000000004");

        var mutableTenant = sp.GetRequiredService<MutableTenantContext>();
        mutableTenant.Set(new TenantContextSnapshot(
            IsAuthenticated: true,
            TenantId: tenantId,
            UserId: michaelId,
            Role: ViacoRoles.PeopleManager,
            AclGroups: new HashSet<string>(
                DemoPersonaDirectory.Personas["michael-gruber"].DefaultAclGroups,
                StringComparer.OrdinalIgnoreCase),
            DisplayName: "Michael Gruber"));

        var orgSeeder = sp.GetRequiredService<ViacoDemoOrgSeeder>();
        await orgSeeder.SeedDemoAsync();

        var journeyDb = sp.GetRequiredService<JourneyDbContext>();
        if (!await journeyDb.JourneyTemplates.AnyAsync(t => t.TenantId == tenantId))
        {
            var template = JourneyTemplate.CreateDefault(tenantId, "engineering-onboarding", 1);
            journeyDb.JourneyTemplates.Add(template);

            var now = DateTimeOffset.UtcNow;

            var maxAssignment = new JourneyAssignment(
                Guid.NewGuid(),
                tenantId,
                maxId,
                "Max Behzadi",
                "Software Engineer",
                "team-platform",
                template.Id,
                template.VersionNo,
                alexId,
                "Alex Gruber",
                "Wien",
                now.AddDays(-7));
            journeyDb.JourneyAssignments.Add(maxAssignment);

            var maxCompletedSteps = new[]
            {
                (1, "step-1-company", now.AddDays(-6)),
                (2, "step-2-products", now.AddDays(-5)),
                (3, "step-3-partners", now.AddDays(-4)),
                (4, "step-4-culture", now.AddDays(-1))
            };
            foreach (var (orderIdx, stepKey, at) in maxCompletedSteps)
            {
                journeyDb.ProgressEvents.Add(new ProgressEvent(
                    Guid.NewGuid(), tenantId, maxAssignment.Id, maxId, stepKey, orderIdx, "STEP_COMPLETED", at));
            }

            var lauraAssignment = new JourneyAssignment(
                Guid.NewGuid(),
                tenantId,
                lauraId,
                "Laura Klein",
                "Platform Engineer",
                "team-ai",
                template.Id,
                template.VersionNo,
                michaelId,
                "Michael Gruber",
                "Graz",
                now.AddDays(-20));
            journeyDb.JourneyAssignments.Add(lauraAssignment);

            foreach (var def in CanonicalJourneySteps.All)
            {
                journeyDb.ProgressEvents.Add(new ProgressEvent(
                    Guid.NewGuid(),
                    tenantId,
                    lauraAssignment.Id,
                    lauraId,
                    def.StepKey,
                    def.OrderIndex,
                    "STEP_COMPLETED",
                    now.AddDays(-(10 - def.OrderIndex))));
            }

            await journeyDb.SaveChangesAsync();
        }

        var knowledgeDb = sp.GetRequiredService<KnowledgeDbContext>();
        var qdrant = sp.GetRequiredService<IQdrantHybridIndexClient>();
        if (!await knowledgeDb.KnowledgeRevisions.AnyAsync(r => r.TenantId == tenantId))
        {
            var now = DateTimeOffset.UtcNow;
            var seedRevisions = new[]
            {
                new KnowledgeRevision(
                    Guid.NewGuid(),
                    tenantId,
                    Guid.NewGuid(),
                    1,
                    "VIACO Plattform & Modularer Monolith",
                    "Wie ist die VIACO Plattform aufgebaut und seit wann existiert VIACO?",
                    "Verifizierte Dokumentation aus Architektur-Review",
                    "VIACO wurde 2018 in Wien gegründet und trennt Onboarding Journey, Wissenshub und Management Hub als modularen Monolithen mit PostgreSQL RLS und Qdrant.",
                    "prod-viaco-platform",
                    "feat-architecture",
                    ["onboarding:general", "team:platform"],
                    ["step-1-company", "step-2-products", "step-4-culture"],
                    alexId,
                    michaelId,
                    null,
                    "docs/architecture/viaco-overview.md",
                    "L1-L28",
                    now.AddDays(-12)),
                new KnowledgeRevision(
                    Guid.NewGuid(),
                    tenantId,
                    Guid.NewGuid(),
                    1,
                    "Advisory Lock Pattern (ExecuteWithAdvisoryLockAsync)",
                    "Wie vermeidet Checkout-Retry PostgreSQL Deadlocks?",
                    "Fehlende Transaktions-Lock-Reihenfolge und fehlendes lock_timeout unter Last",
                    "Nutze `ExecuteWithAdvisoryLockAsync` mit `SET LOCAL lock_timeout = '2000ms'` und exponentiellem Backoff.",
                    "prod-viaco-platform",
                    "feat-checkout",
                    ["onboarding:general", "team:platform", "repo:viaco-web"],
                    ["step-1-company", "step-5-team-org", "step-6-technical"],
                    alexId,
                    michaelId,
                    null,
                    "src/Modules/Journey/CheckoutLocking.cs",
                    "L10-L38",
                    now.AddDays(-5)),
                new KnowledgeRevision(
                    Guid.NewGuid(),
                    tenantId,
                    Guid.NewGuid(),
                    1,
                    "DSGVO Voice Retention & Hybrid ACL Retrieval",
                    "Wie schützt VIACO Sprachaufnahmen und Qdrant-Abfragen nach DSGVO?",
                    "EU Sovereign Cloud & 2-stufiger PostgreSQL ACL Re-Check",
                    "Sprachaufnahmen werden nach Transkript-Bestätigung sofort gelöscht (`AudioBlobPurgedAtUtc`); Qdrant-Treffer werden vor Text-Hydrierung gegen PostgreSQL ACLs verifiziert.",
                    "prod-viaco-ai",
                    "feat-security",
                    ["onboarding:general", "team:platform"],
                    ["step-3-partners", "step-4-culture", "step-6-technical"],
                    alexId,
                    michaelId,
                    null,
                    "docs/compliance/gdpr-rag-controls.md",
                    "L5-L42",
                    now.AddDays(-3))
            };

            knowledgeDb.KnowledgeRevisions.AddRange(seedRevisions);
            await knowledgeDb.SaveChangesAsync();

            var points = seedRevisions.Select(rev =>
            {
                var content = $"{rev.Title}\nProblem: {rev.Problem}\nUrsache: {rev.RootCause}\nLösung: {rev.Solution}";
                return new QdrantHybridPoint(
                    QdrantPointIdGenerator.CreateDeterministic(rev.TenantId, rev.Id, 0),
                    DeterministicVectorizer.CreateDenseVector(content),
                    DeterministicVectorizer.CreateSparseTerms(content),
                    new QdrantPointPayload(
                        rev.TenantId,
                        rev.Id,
                        rev.KnowledgeUnitId,
                        rev.RevisionNo,
                        rev.Status,
                        rev.ProductKey,
                        rev.FeatureKey,
                        rev.AllowedAclGroups.ToArray(),
                        rev.StepKeys.ToArray(),
                        rev.ApprovedByUserId,
                        rev.SourceUri,
                        rev.LineRange,
                        content));
            }).ToArray();

            await qdrant.UpsertAsync(points);
        }

        var mgmtDb = sp.GetRequiredService<ManagementDbContext>();
        if (!await mgmtDb.AccessGrants.AnyAsync(g => g.TenantId == tenantId))
        {
            var now = DateTimeOffset.UtcNow;
            mgmtDb.AccessGrants.AddRange(
                new AccessGrant(Guid.NewGuid(), tenantId, maxId, "onboarding:general", "Basis Onboarding", michaelId, now.AddDays(-7)),
                new AccessGrant(Guid.NewGuid(), tenantId, maxId, "team:platform", "Platform Core Wissen", michaelId, now.AddDays(-7)),
                new AccessGrant(Guid.NewGuid(), tenantId, maxId, "repo:viaco-web", "Frontend Repository", michaelId, now.AddDays(-6)),
                new AccessGrant(Guid.NewGuid(), tenantId, lauraId, "team:ai", "AI & Retrieval", michaelId, now.AddDays(-20)));
            await mgmtDb.SaveChangesAsync();
        }
    }
}
