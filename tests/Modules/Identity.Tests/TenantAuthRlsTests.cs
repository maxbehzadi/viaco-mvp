using System.Security.Claims;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Viaco.Modules.Identity.Application.Auth;
using Viaco.Modules.Identity.Domain;
using Viaco.Modules.Identity.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Tests;

public sealed class TenantAuthRlsTests
{
    [Fact]
    public void ClaimsContextExtractor_ExtractsTenantUserRoleAndAclGroupsStrictlyFromClaims()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ViacoClaimTypes.TenantId, tenantId.ToString()),
            new Claim(ViacoClaimTypes.Subject, userId.ToString()),
            new Claim(ViacoClaimTypes.Role, ViacoRoles.Engineer),
            new Claim(ViacoClaimTypes.AclGroup, "repo:viaco-core"),
            new Claim(ViacoClaimTypes.AclGroup, "team:platform")
        ], "Bearer"));

        var extractor = new ClaimsContextExtractor();
        var context = extractor.Extract(principal);

        context.IsAuthenticated.Should().BeTrue();
        context.TenantId.Should().Be(tenantId);
        context.UserId.Should().Be(userId);
        context.Role.Should().Be(ViacoRoles.Engineer);
        context.AclGroups.Should().BeEquivalentTo(["repo:viaco-core", "team:platform"]);
    }

    [Fact]
    public void ClaimsContextExtractor_ThrowsWhenTenantIdClaimMissing()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ViacoClaimTypes.Subject, Guid.NewGuid().ToString()),
            new Claim(ViacoClaimTypes.Role, ViacoRoles.NewHire)
        ], "Bearer"));

        var extractor = new ClaimsContextExtractor();

        var act = () => extractor.Extract(principal);
        act.Should().Throw<UnauthorizedAccessException>();
    }

    [Fact]
    public void RbacAclPolicyGuard_DeniesCrossTenantAndMissingAclOverlap()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var context = new TenantContextSnapshot(
            IsAuthenticated: true,
            TenantId: tenantA,
            UserId: Guid.NewGuid(),
            Role: ViacoRoles.NewHire,
            AclGroups: new HashSet<string>(["onboarding:general", "team:payments"]));

        var guard = new RbacAclPolicyGuard();

        guard.Invoking(g => g.EnsureTenantAndAclAccess(context, tenantB, ["onboarding:general"]))
            .Should().Throw<ForbiddenAccessException>();

        guard.Invoking(g => g.EnsureTenantAndAclAccess(context, tenantA, ["repo:secrets"]))
            .Should().Throw<ForbiddenAccessException>();

        guard.Invoking(g => g.EnsureRole(context, ViacoRoles.PeopleManager))
            .Should().Throw<ForbiddenAccessException>();

        guard.EnsureTenantAndAclAccess(context, tenantA, ["team:payments", "repo:other"]);
    }

    [Fact]
    public void IdentityDbContext_EnforcesGlobalTenantQueryFilterAcrossTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dbName = $"identity-rls-test-{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var mutableTenant = new MutableTenantContext();
        mutableTenant.Set(new TenantContextSnapshot(true, tenantA, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["all"])));

        using (var seedCtx = new IdentityDbContext(options, mutableTenant))
        {
            seedCtx.TenantUsers.Add(new TenantUser(
                Guid.NewGuid(), tenantA, "max.behzadi@viaco.local", "Max Behzadi", ViacoRoles.NewHire, ["onboarding:general"]));
            seedCtx.TenantUsers.Add(new TenantUser(
                Guid.NewGuid(), tenantB, "other.tenant@acme.local", "Other Tenant User", ViacoRoles.NewHire, ["onboarding:general"]));
            seedCtx.SaveChanges();
        }

        using var queryCtx = new IdentityDbContext(options, mutableTenant);
        var tenantAResults = queryCtx.TenantUsers.ToList();
        tenantAResults.Should().HaveCount(1);
        tenantAResults.Single().TenantId.Should().Be(tenantA);

        mutableTenant.Set(new TenantContextSnapshot(true, tenantB, Guid.NewGuid(), ViacoRoles.PeopleManager, new HashSet<string>(["all"])));
        var tenantBResults = queryCtx.TenantUsers.ToList();
        tenantBResults.Should().HaveCount(1);
        tenantBResults.Single().TenantId.Should().Be(tenantB);
    }

    [Fact]
    public void PostgresRlsHelper_GeneratesForceRlsPolicyAndSessionConfigSql()
    {
        var ddl = PostgresRlsHelper.BuildTableRlsSql("identity", "tenant_users");
        ddl.Should().Contain("ENABLE ROW LEVEL SECURITY");
        ddl.Should().Contain("FORCE ROW LEVEL SECURITY");
        ddl.Should().Contain("current_setting('app.current_tenant_id', true)::uuid");

        var sessionSql = PostgresRlsHelper.SetTenantSessionSql;
        sessionSql.Should().Contain("set_config('app.current_tenant_id'");
    }
}
