namespace Viaco.Shared.Tenancy;

public static class ViacoClaimTypes
{
    public const string TenantId = "tenant_id";
    public const string Subject = "sub";
    public const string Role = "role";
    public const string AclGroup = "acl_group";
    public const string DisplayName = "display_name";
}

public static class ViacoRoles
{
    public const string PeopleManager = "PeopleManager";
    public const string SmeReviewer = "SmeReviewer";
    public const string Engineer = "Engineer";
    public const string NewHire = "NewHire";
}
