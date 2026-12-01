using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Management.Application.Metrics;
using Viaco.Modules.Management.Application.Onboardings;
using Viaco.Modules.Management.Infrastructure;
using Viaco.Shared.Journey;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Management.Api;

public static class ManagementModule
{
    public const string ModuleName = "Management";

    public static IServiceCollection AddManagementModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var connectionString = configuration?.GetConnectionString("DefaultConnection");
        var usePostgres = configuration?.GetValue("Database:UsePostgres", false) ?? false;

        services.AddDbContext<ManagementDbContext>((sp, options) =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
                options.AddInterceptors(sp.GetRequiredService<TenantRlsConnectionInterceptor>());
            }
            else
            {
                options.UseInMemoryDatabase("viaco-management");
            }
        });

        services.AddScoped<IManagementDataStore>(sp => sp.GetRequiredService<ManagementDbContext>());
        services.AddScoped<GetManagementMetricsQueryHandler>();
        services.AddScoped<GetManagementOnboardingsQueryHandler>();
        services.AddScoped<CreateAssignmentManagementHandler>();
        services.AddScoped<UpdateMentorManagementHandler>();
        services.AddScoped<GrantAccessHandler>();
        services.AddScoped<RevokeAccessHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var management = endpoints.MapGroup("/api/v1/management").RequireAuthorization();

        management.MapGet("/metrics", async (
            GetManagementMetricsQueryHandler handler,
            CancellationToken ct) =>
        {
            var metrics = await handler.HandleAsync(cancellationToken: ct);
            return Results.Ok(metrics);
        });

        management.MapGet("/onboardings", async (
            GetManagementOnboardingsQueryHandler handler,
            CancellationToken ct) =>
        {
            var onboardings = await handler.HandleAsync(ct);
            return Results.Ok(onboardings);
        });

        management.MapPost("/access-grants", async (
            CreateAccessGrantRequest request,
            GrantAccessHandler handler,
            CancellationToken ct) =>
        {
            var grant = await handler.HandleAsync(request, ct);
            return Results.Created($"/api/v1/management/access-grants/{grant.Id}", grant);
        });

        management.MapDelete("/access-grants/{id:guid}", async (
            Guid id,
            RevokeAccessHandler handler,
            CancellationToken ct) =>
        {
            var revoked = await handler.HandleAsync(id, ct);
            return revoked ? Results.NoContent() : Results.NotFound();
        });

        endpoints.MapPost("/api/v1/journeys/assignments", async (
            CreateAssignmentContractRequest request,
            CreateAssignmentManagementHandler handler,
            CancellationToken ct) =>
        {
            var summary = await handler.HandleAsync(request, ct);
            return Results.Created($"/api/v1/journeys/assignments/{summary.AssignmentId}", summary);
        }).RequireAuthorization();

        endpoints.MapPut("/api/v1/assignments/{id:guid}/mentor", async (
            Guid id,
            UpdateMentorRequest request,
            UpdateMentorManagementHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(id, request, ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).RequireAuthorization();

        return endpoints;
    }
}
