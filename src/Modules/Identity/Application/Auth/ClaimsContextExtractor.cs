using System.Security.Claims;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Application.Auth;

public interface IClaimsContextExtractor
{
    TenantContextSnapshot Extract(ClaimsPrincipal principal);
}

public sealed class ClaimsContextExtractor : IClaimsContextExtractor
{
    public TenantContextSnapshot Extract(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("Authenticated principal is required.");
        }

        var tenantValue = principal.FindFirst(ViacoClaimTypes.TenantId)?.Value;
        if (!Guid.TryParse(tenantValue, out var tenantId) || tenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Valid 'tenant_id' claim is required.");
        }

        var userValue = principal.FindFirst(ViacoClaimTypes.Subject)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userValue, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Valid 'sub' user claim is required.");
        }

        var role = principal.FindFirst(ViacoClaimTypes.Role)?.Value
            ?? principal.FindFirst(ClaimTypes.Role)?.Value
            ?? throw new UnauthorizedAccessException("Valid 'role' claim is required.");

        var displayName = principal.FindFirst(ViacoClaimTypes.DisplayName)?.Value
            ?? principal.Identity?.Name
            ?? string.Empty;

        var aclGroups = principal.FindAll(ViacoClaimTypes.AclGroup)
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new TenantContextSnapshot(
            IsAuthenticated: true,
            TenantId: tenantId,
            UserId: userId,
            Role: role,
            AclGroups: aclGroups,
            DisplayName: displayName);
    }
}
