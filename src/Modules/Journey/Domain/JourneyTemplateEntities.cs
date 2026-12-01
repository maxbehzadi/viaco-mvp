using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Domain;

public sealed record CanonicalStepDefinition(
    int OrderIndex,
    string StepKey,
    string Title,
    string Subtitle,
    string TimelineBadge,
    string SummaryContent);

public static class CanonicalJourneySteps
{
    public static readonly IReadOnlyList<CanonicalStepDefinition> All =
    [
        new(1, "step-1-company", "Über VIACO", "Unternehmensgeschichte, Mission & Meilensteine", "2018 – Heute",
            "VIACO verbindet operative Engineering-Erfahrung mit strukturierter Einarbeitung. Gegründet 2018 in Wien, begleitet die Plattform Enterprise-Teams von Tag 1 bis zur produktiven Code-Übergabe."),
        new(2, "step-2-products", "Produkte", "VIACO Platform, Wissenshub & VIACO AI Mentor", "Kernprodukte",
            "Die Plattform besteht aus drei Modulen: VIACO Journey (7-Schritte-Onboarding), VIACO Wissenshub (Voice/Chat-Capture mit SME-Freigabe) und VIACO Hub (Management-Read-Models)."),
        new(3, "step-3-partners", "Partner", "EU Sovereign Cloud & DSGVO-Infrastrukturpartner", "EU / DSGVO",
            "Alle Kundendaten, Voice-Transkripte und Vektorindizes verbleiben in isolierten EU-Rechenzentren mit strikter Tenant-Isolation und automatischer Audio-Löschung."),
        new(4, "step-4-culture", "Unternehmenskultur", "Qualitätsprinzipien, Review-Kultur & Wissensweitergabe", "Teamkultur",
            "Keine ungeprüften Annahmen in der Produktion: Jede betriebliche Erkenntnis wird mit Evidenz belegt, durch ein zweites Augenpaar geprüft und nachvollziehbar versioniert."),
        new(5, "step-5-team-org", "Team & Organisation", "Teams, Verantwortlichkeiten & Ansprechpartner", "Organisation",
            "Platform Core (Michael Gruber, Alex Gruber) verantwortet die Core-Services; AI & Retrieval Systems betreut Qdrant-Hybrid-Suche und Guardrails."),
        new(6, "step-6-technical", "Technische Einführung", "Architektur, historische Incidents, Code-Referenzen & First Task", "Engineering",
            "Modulare Monolith-Architektur (.NET + Angular + PostgreSQL RLS + Qdrant). Enthält verifizierte Incident-Learnings, Code-Referenzen und eine sichere erste Aufgabe."),
        new(7, "step-7-handoff", "Abschluss", "Bereitschafts-Checkliste & Übergabe ans Zielteam", "Heute",
            "Abschlussgespräch mit Mentor und People Manager sowie Freischaltung der produktiven Team-Repositories.")
    ];
}

public sealed class JourneyTemplate : ITenantEntity
{
    private JourneyTemplate()
    {
        RoleKey = string.Empty;
        Title = string.Empty;
    }

    public JourneyTemplate(
        Guid id,
        Guid tenantId,
        string roleKey,
        string title,
        int versionNo,
        DateTimeOffset createdAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        RoleKey = roleKey.Trim();
        Title = title.Trim();
        VersionNo = versionNo;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string RoleKey { get; private set; }
    public string Title { get; private set; }
    public int VersionNo { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public List<JourneyStep> Steps { get; private set; } = [];

    public static JourneyTemplate CreateDefault(Guid tenantId, string roleKey, int versionNo = 1)
    {
        var tpl = new JourneyTemplate(
            Guid.NewGuid(),
            tenantId,
            roleKey,
            $"VIACO Onboarding Journey ({roleKey})",
            versionNo,
            DateTimeOffset.UtcNow);

        foreach (var def in CanonicalJourneySteps.All)
        {
            tpl.Steps.Add(new JourneyStep(
                Guid.NewGuid(),
                tenantId,
                tpl.Id,
                def.OrderIndex,
                def.StepKey,
                def.Title,
                def.Subtitle,
                def.TimelineBadge,
                def.SummaryContent));
        }

        return tpl;
    }
}

public sealed class JourneyStep : ITenantEntity
{
    private JourneyStep()
    {
        StepKey = string.Empty;
        Title = string.Empty;
        Subtitle = string.Empty;
        TimelineBadge = string.Empty;
        ContentMarkdown = string.Empty;
    }

    public JourneyStep(
        Guid id,
        Guid tenantId,
        Guid templateId,
        int orderIndex,
        string stepKey,
        string title,
        string subtitle,
        string timelineBadge,
        string contentMarkdown)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        TemplateId = templateId;
        OrderIndex = orderIndex;
        StepKey = stepKey.Trim();
        Title = title.Trim();
        Subtitle = subtitle.Trim();
        TimelineBadge = timelineBadge.Trim();
        ContentMarkdown = contentMarkdown.Trim();
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid TemplateId { get; private set; }
    public int OrderIndex { get; private set; }
    public string StepKey { get; private set; }
    public string Title { get; private set; }
    public string Subtitle { get; private set; }
    public string TimelineBadge { get; private set; }
    public string ContentMarkdown { get; private set; }
}

public sealed class JourneyStepContentBinding : ITenantEntity
{
    private JourneyStepContentBinding() { }

    public JourneyStepContentBinding(
        Guid id,
        Guid tenantId,
        Guid journeyStepId,
        Guid knowledgeRevisionId,
        DateTimeOffset boundAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        JourneyStepId = journeyStepId;
        KnowledgeRevisionId = knowledgeRevisionId;
        BoundAtUtc = boundAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid JourneyStepId { get; private set; }
    public Guid KnowledgeRevisionId { get; private set; }
    public DateTimeOffset BoundAtUtc { get; private set; }
}
