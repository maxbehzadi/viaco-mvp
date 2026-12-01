using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Identity.Application.Auth;
using Viaco.Modules.Identity.Application.Org;
using Viaco.Modules.Identity.Domain.Org;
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

        services.AddScoped<IOrgDataStore>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddSingleton<OrgRelationGraphValidator>();
        services.AddScoped<StageOrgImportCommandHandler>();
        services.AddScoped<GetOrgImportDiffQueryHandler>();
        services.AddScoped<PublishOrgImportCommandHandler>();
        services.AddScoped<ViacoDemoOrgSeeder>();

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

        var orgGroup = endpoints.MapGroup("/api/v1/org").RequireAuthorization();

        orgGroup.MapPost("/imports", async (
            StageOrgImportRequest request,
            StageOrgImportCommandHandler handler,
            CancellationToken ct) =>
        {
            var batch = await handler.HandleAsync(request, ct);
            return Results.Created($"/api/v1/org/imports/{batch.Id}", new
            {
                id = batch.Id,
                tenantId = batch.TenantId,
                sourceName = batch.SourceName,
                status = batch.Status.ToString(),
                createdAtUtc = batch.CreatedAtUtc
            });
        });

        orgGroup.MapGet("/imports/{id:guid}/diff", async (
            Guid id,
            GetOrgImportDiffQueryHandler handler,
            CancellationToken ct) =>
        {
            var diff = await handler.HandleAsync(id, ct);
            return diff is null ? Results.NotFound() : Results.Ok(diff);
        });

        orgGroup.MapPost("/imports/{id:guid}/publish", async (
            Guid id,
            PublishOrgImportCommandHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(id, ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            }
            catch (OrgBatchAlreadyPublishedException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        orgGroup.MapPost("/seed-demo", async (
            ViacoDemoOrgSeeder seeder,
            CancellationToken ct) =>
        {
            var summary = await seeder.SeedDemoAsync(ct);
            return Results.Ok(summary);
        });

        return endpoints;
    }
}
