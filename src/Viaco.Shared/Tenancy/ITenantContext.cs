namespace Viaco.Shared.Tenancy;

public interface ITenantContext
{
    bool IsAuthenticated { get; }
    Guid TenantId { get; }
    Guid UserId { get; }
    string Role { get; }
    string DisplayName { get; }
    IReadOnlySet<string> AclGroups { get; }
}

public sealed record TenantContextSnapshot(
    bool IsAuthenticated,
    Guid TenantId,
    Guid UserId,
    string Role,
    IReadOnlySet<string> AclGroups,
    string DisplayName = "") : ITenantContext;

public sealed class MutableTenantContext : ITenantContext
{
    private TenantContextSnapshot _snapshot = new(
        IsAuthenticated: false,
        TenantId: Guid.Empty,
        UserId: Guid.Empty,
        Role: string.Empty,
        AclGroups: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
        DisplayName: string.Empty);

    public bool IsAuthenticated => _snapshot.IsAuthenticated;
    public Guid TenantId => _snapshot.TenantId;
    public Guid UserId => _snapshot.UserId;
    public string Role => _snapshot.Role;
    public string DisplayName => _snapshot.DisplayName;
    public IReadOnlySet<string> AclGroups => _snapshot.AclGroups;

    public void Set(TenantContextSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
    }
}
