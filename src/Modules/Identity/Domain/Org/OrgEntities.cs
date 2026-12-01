using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Domain.Org;

public abstract class OrgEntityBase : ITenantEntity
{
    protected OrgEntityBase()
    {
        ExternalKey = string.Empty;
        Name = string.Empty;
    }

    protected OrgEntityBase(Guid id, Guid tenantId, string externalKey, string name)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(externalKey))
        {
            throw new ArgumentException("ExternalKey must be non-empty.", nameof(externalKey));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name must be non-empty.", nameof(name));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        ExternalKey = externalKey.Trim();
        Name = name.Trim();
    }

    public Guid Id { get; protected set; }
    public Guid TenantId { get; protected set; }
    public string ExternalKey { get; protected set; }
    public string Name { get; protected set; }

    public void UpdateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name must be non-empty.", nameof(name));
        }

        Name = name.Trim();
    }
}

public sealed class Organization : OrgEntityBase
{
    private Organization() { }

    public Organization(Guid id, Guid tenantId, string externalKey, string name, string? description = null)
        : base(id, tenantId, externalKey, name)
    {
        Description = description;
    }

    public string? Description { get; private set; }
    public void UpdateDescription(string? description) => Description = description;
}

public sealed class Department : OrgEntityBase
{
    private Department() { }

    public Department(Guid id, Guid tenantId, string externalKey, string name, Guid? organizationId = null)
        : base(id, tenantId, externalKey, name)
    {
        OrganizationId = organizationId;
    }

    public Guid? OrganizationId { get; private set; }
    public void AssignOrganization(Guid? organizationId) => OrganizationId = organizationId;
}

public sealed class Team : OrgEntityBase
{
    private Team() { }

    public Team(Guid id, Guid tenantId, string externalKey, string name, Guid? departmentId = null)
        : base(id, tenantId, externalKey, name)
    {
        DepartmentId = departmentId;
    }

    public Guid? DepartmentId { get; private set; }
    public void AssignDepartment(Guid? departmentId) => DepartmentId = departmentId;
}

public sealed class Product : OrgEntityBase
{
    private Product() { }

    public Product(Guid id, Guid tenantId, string externalKey, string name, string? summary = null)
        : base(id, tenantId, externalKey, name)
    {
        Summary = summary;
    }

    public string? Summary { get; private set; }
    public void UpdateSummary(string? summary) => Summary = summary;
}

public sealed class Partner : OrgEntityBase
{
    private Partner() { }

    public Partner(Guid id, Guid tenantId, string externalKey, string name, string? category = null)
        : base(id, tenantId, externalKey, name)
    {
        Category = category;
    }

    public string? Category { get; private set; }
    public void UpdateCategory(string? category) => Category = category;
}

public sealed class Person : OrgEntityBase
{
    private Person()
    {
        Email = string.Empty;
        Role = string.Empty;
    }

    public Person(
        Guid id,
        Guid tenantId,
        string externalKey,
        string displayName,
        string email,
        string role,
        string? location = null)
        : base(id, tenantId, externalKey, displayName)
    {
        Email = email.Trim();
        Role = role.Trim();
        Location = location;
    }

    public string Email { get; private set; }
    public string Role { get; private set; }
    public string? Location { get; private set; }

    public void UpdateProfile(string displayName, string email, string role, string? location)
    {
        UpdateName(displayName);
        Email = email.Trim();
        Role = role.Trim();
        Location = location;
    }
}

public sealed class OrgMembership : ITenantEntity
{
    private OrgMembership()
    {
        RoleTitle = string.Empty;
    }

    public OrgMembership(
        Guid id,
        Guid tenantId,
        Guid personId,
        Guid teamId,
        string roleTitle,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validToUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TenantId = tenantId;
        PersonId = personId;
        TeamId = teamId;
        RoleTitle = roleTitle.Trim();
        ValidFromUtc = validFromUtc;
        ValidToUtc = validToUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid TeamId { get; private set; }
    public string RoleTitle { get; private set; }
    public DateTimeOffset? ValidFromUtc { get; private set; }
    public DateTimeOffset? ValidToUtc { get; private set; }
}
