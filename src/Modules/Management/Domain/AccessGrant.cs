using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Domain;

public sealed class AccessGrant : ITenantEntity
{
    private AccessGrant()
    {
        AclGroup = string.Empty;
        ScopeDescription = string.Empty;
    }

    public AccessGrant(
        Guid id,
        Guid tenantId,
        Guid userId,
        string aclGroup,
        string scopeDescription,
        Guid grantedByUserId,
        DateTimeOffset grantedAtUtc)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        if (userId == Guid.Empty) throw new ArgumentException("UserId must be non-empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(aclGroup)) throw new ArgumentException("AclGroup is required.", nameof(aclGroup));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        UserId = userId;
        AclGroup = aclGroup.Trim();
        ScopeDescription = scopeDescription.Trim();
        GrantedByUserId = grantedByUserId;
        GrantedAtUtc = grantedAtUtc;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string AclGroup { get; private set; }
    public string ScopeDescription { get; private set; }
    public Guid GrantedByUserId { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public void Revoke(DateTimeOffset revokedAtUtc)
    {
        IsActive = false;
        RevokedAtUtc = revokedAtUtc;
    }
}
