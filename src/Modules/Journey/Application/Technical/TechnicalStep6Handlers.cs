using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Journey.Application.Progress;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Shared.Knowledge;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Application.Technical;

public sealed record CodeReferenceDto(
    string FilePath,
    string CommitSha,
    int StartLine,
    int EndLine,
    string RequiredAclGroup,
    string CodeSnippet);

public sealed record HistoricalBugLessonDto(
    Guid RevisionId,
    string Title,
    string Problem,
    string? RootCause,
    string Solution,
    string SourceUri);

public sealed record SafeFirstTaskDto(
    string Title,
    string Description,
    string TargetFile,
    string VerificationCommand);

public sealed record TechnicalIntroDetailsDto(
    string Product,
    string Component,
    string Feature,
    string[] Dependencies,
    IReadOnlyList<HistoricalBugLessonDto> HistoricalBugs,
    IReadOnlyList<CodeReferenceDto> CodeReferences,
    SafeFirstTaskDto SafeFirstTask);

public sealed class GetStep6TechnicalIntroQueryHandler(
    IJourneyDataStore dataStore,
    ITenantContext tenantContext,
    RbacAclPolicyGuard guard,
    IPublishedKnowledgeReadStore knowledgeReadStore)
{
    private static readonly string[] RequiredPriorSteps =
    [
        "step-1-company",
        "step-2-products",
        "step-3-partners",
        "step-4-culture",
        "step-5-team-org"
    ];

    private static readonly CodeReferenceDto[] CatalogCodeReferences =
    [
        new(
            FilePath: "web/src/app/features/journey/onboarding-journey.component.ts",
            CommitSha: "979ba51",
            StartLine: 18,
            EndLine: 44,
            RequiredAclGroup: "repo:viaco-web",
            CodeSnippet: "readonly activeStep = computed(() => this.steps().find(s => s.stepKey === this.selectedStepKey()));"),
        new(
            FilePath: "src/Modules/Journey/Application/Progress/JourneyProgressHandlers.cs",
            CommitSha: "979ba51",
            StartLine: 185,
            EndLine: 232,
            RequiredAclGroup: "repo:viaco-core",
            CodeSnippet: "public async Task<CompleteStepResultDto> HandleAsync(string stepKey, CancellationToken cancellationToken = default)")
    ];

    public async Task<TechnicalIntroDetailsDto> HandleAsync(CancellationToken cancellationToken = default)
    {
        guard.EnsureAuthenticated(tenantContext);

        var loader = new GetMyJourneyHandler(dataStore, tenantContext, guard);
        var assignment = await loader.EnsureOrLoadAssignmentAsync(cancellationToken);

        var completedKeys = (await dataStore.ProgressEvents
            .Where(e => e.TenantId == tenantContext.TenantId &&
                        e.AssignmentId == assignment.Id &&
                        e.EventType == "STEP_COMPLETED")
            .Select(e => e.StepKey)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (RequiredPriorSteps.Any(req => !completedKeys.Contains(req)))
        {
            throw new ForbiddenAccessException(
                "Step 'step-6-technical' is locked until prerequisite steps 1-5 are completed.");
        }

        var revisions = await knowledgeReadStore.GetPublishedRevisionsAsync(
            tenantContext.TenantId,
            tenantContext.AclGroups,
            cancellationToken);

        var historicalBugs = revisions
            .Where(r => r.StepKeys.Contains("step-6-technical", StringComparer.OrdinalIgnoreCase) || r.StepKeys.Length == 0)
            .Select(r => new HistoricalBugLessonDto(
                r.Id,
                r.Title,
                r.Problem,
                r.RootCause,
                r.Solution,
                $"{r.SourceUri}#{r.LineRange}"))
            .ToList();

        var authorizedCodeRefs = CatalogCodeReferences
            .Where(c => tenantContext.AclGroups.Contains(c.RequiredAclGroup))
            .ToList();

        return new TechnicalIntroDetailsDto(
            Product: "VIACO Platform",
            Component: "Modular Monolith & Onboarding Engine",
            Feature: "Idempotent Step Progression & ACL-Enforced Knowledge Retrieval",
            Dependencies: ["PostgreSQL 16 (RLS)", "Qdrant Hybrid Index", "OutboxBackgroundWorker", "Angular 22 Signals"],
            HistoricalBugs: historicalBugs,
            CodeReferences: authorizedCodeRefs,
            SafeFirstTask: new SafeFirstTaskDto(
                Title: "Health Check Badge im Journey-Header prüfen",
                Description: "Erweitere den Unit-Test für den Step-Status-Indikator, ohne bestehende ProgressEvents zu verändern.",
                TargetFile: "web/src/app/features/journey/onboarding-journey.component.spec.ts",
                VerificationCommand: "npm --prefix web test -- --watch=false"));
    }
}
