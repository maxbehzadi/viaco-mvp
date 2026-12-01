using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Domain;

public sealed class TenantUser : ITenantEntity
{
    private TenantUser()
    {
        Email = string.Empty;
        DisplayName = string.Empty;
        Role = string.Empty;
    }

    public TenantUser(
        Guid id,
        Guid tenantId,
        string email,
        string displayName,
        string role,
        IReadOnlyCollection<string> aclGroups)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        Email = email.Trim();
        DisplayName = displayName.Trim();
        Role = role.Trim();
        AclGroups = aclGroups.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Email { get; private set; }
    public string DisplayName { get; private set; }
    public string Role { get; private set; }
    public List<string> AclGroups { get; private set; } = [];

    public void UpdateAclGroups(IEnumerable<string> aclGroups)
    {
        AclGroups = aclGroups.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
