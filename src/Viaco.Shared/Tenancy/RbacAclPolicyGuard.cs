namespace Viaco.Shared.Tenancy;

public sealed class RbacAclPolicyGuard
{
    public void EnsureAuthenticated(ITenantContext context)
    {
        if (!context.IsAuthenticated || context.TenantId == Guid.Empty || context.UserId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Authenticated tenant context is required.");
        }
    }

    public void EnsureRole(ITenantContext context, params string[] allowedRoles)
    {
        EnsureAuthenticated(context);

        if (!allowedRoles.Contains(context.Role, StringComparer.OrdinalIgnoreCase))
        {
            throw new ForbiddenAccessException(
                $"Role '{context.Role}' is not authorized. Required: {string.Join(", ", allowedRoles)}.");
        }
    }

    public void EnsureTenantAndAclAccess(
        ITenantContext context,
        Guid resourceTenantId,
        IReadOnlyCollection<string> resourceAclGroups)
    {
        EnsureAuthenticated(context);

        if (context.TenantId != resourceTenantId)
        {
            throw new ForbiddenAccessException("Cross-tenant resource access is forbidden.");
        }

        if (resourceAclGroups.Count == 0)
        {
            return;
        }

        var hasIntersection = resourceAclGroups.Any(group => context.AclGroups.Contains(group));
        if (!hasIntersection)
        {
            throw new ForbiddenAccessException("User ACL groups do not intersect resource ACL groups.");
        }
    }
}
