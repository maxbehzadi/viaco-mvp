using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Identity.Application.Auth;
using Viaco.Modules.Identity.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Api;

public static class IdentityModule
{
    public const string ModuleName = "Identity";

    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddScoped<MutableTenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<MutableTenantContext>());
        services.AddSingleton<IClaimsContextExtractor, ClaimsContextExtractor>();
        services.AddSingleton<RbacAclPolicyGuard>();
        services.AddScoped<TenantRlsConnectionInterceptor>();

        var connectionString = configuration?.GetConnectionString("DefaultConnection");
        var usePostgres = configuration?.GetValue("Database:UsePostgres", false) ?? false;

        services.AddDbContext<IdentityDbContext>((sp, options) =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
                options.AddInterceptors(sp.GetRequiredService<TenantRlsConnectionInterceptor>());
            }
            else
            {
                options.UseInMemoryDatabase("viaco-identity");
            }
        });

        services.AddAuthentication(ViacoAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ViacoAuthenticationHandler>(
                ViacoAuthenticationHandler.SchemeName,
                _ => { });

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/identity").RequireAuthorization();

        group.MapGet("/me", (ITenantContext tenantContext, RbacAclPolicyGuard guard) =>
        {
            guard.EnsureAuthenticated(tenantContext);
            return Results.Ok(new
            {
                tenantId = tenantContext.TenantId,
                userId = tenantContext.UserId,
                role = tenantContext.Role,
                displayName = tenantContext.DisplayName,
                aclGroups = tenantContext.AclGroups.OrderBy(g => g).ToArray()
            });
        });

        group.MapGet("/manager-check", (ITenantContext tenantContext, RbacAclPolicyGuard guard) =>
        {
            guard.EnsureRole(tenantContext, ViacoRoles.PeopleManager);
            return Results.Ok(new { authorized = true, tenantId = tenantContext.TenantId });
        });

        return endpoints;
    }
}
