using System.Security.Claims;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Application.Auth;

public sealed record DemoPersonaSpec(
    string PersonaKey,
    Guid UserId,
    string DisplayName,
    string Email,
    string Role,
    string[] DefaultAclGroups);

public static class DemoPersonaDirectory
{
    public static readonly Guid DefaultViacoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static readonly IReadOnlyDictionary<string, DemoPersonaSpec> Personas =
        new Dictionary<string, DemoPersonaSpec>(StringComparer.OrdinalIgnoreCase)
        {
            ["max-behzadi"] = new DemoPersonaSpec(
                "max-behzadi",
                Guid.Parse("10000000-0000-0000-0000-000000000001"),
                "Max Behzadi",
                "max.behzadi@viaco.local",
                ViacoRoles.NewHire,
                ["onboarding:general", "team:platform", "repo:viaco-web"]),
            ["alex-gruber"] = new DemoPersonaSpec(
                "alex-gruber",
                Guid.Parse("10000000-0000-0000-0000-000000000002"),
                "Alex Gruber",
                "alex.gruber@viaco.local",
                ViacoRoles.Engineer,
                ["onboarding:general", "team:platform", "repo:viaco-core", "repo:viaco-web", "sme:review"]),
            ["michael-gruber"] = new DemoPersonaSpec(
                "michael-gruber",
                Guid.Parse("10000000-0000-0000-0000-000000000003"),
                "Michael Gruber",
                "michael.gruber@viaco.local",
                ViacoRoles.PeopleManager,
                ["onboarding:general", "team:platform", "management:hub", "sme:review", "repo:viaco-core", "repo:viaco-web"])
        };

    public static bool TryCreateDemoPrincipal(string token, out ClaimsPrincipal? principal)
    {
        principal = null;
        if (!token.StartsWith("demo:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var parts = token.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is < 2 or > 3)
        {
            return false;
        }

        if (!Personas.TryGetValue(parts[1], out var spec))
        {
            return false;
        }

        var tenantId = DefaultViacoTenantId;
        if (parts.Length == 3 && (!Guid.TryParse(parts[2], out tenantId) || tenantId == Guid.Empty))
        {
            return false;
        }

        var claims = new List<Claim>
        {
            new(ViacoClaimTypes.TenantId, tenantId.ToString()),
            new(ViacoClaimTypes.Subject, spec.UserId.ToString()),
            new(ViacoClaimTypes.Role, spec.Role),
            new(ViacoClaimTypes.DisplayName, spec.DisplayName),
            new(ClaimTypes.Name, spec.DisplayName)
        };

        foreach (var group in spec.DefaultAclGroups)
        {
            claims.Add(new Claim(ViacoClaimTypes.AclGroup, group));
        }

        principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "ViacoBearer"));
        return true;
    }
}
