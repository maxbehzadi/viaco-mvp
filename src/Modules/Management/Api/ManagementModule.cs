using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Management.Application.Metrics;

namespace Viaco.Modules.Management.Api;

public static class ManagementModule
{
    public const string ModuleName = "Management";

    public static IServiceCollection AddManagementModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddScoped<GetManagementMetricsQueryHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/management").RequireAuthorization();

        group.MapGet("/metrics", async (
            GetManagementMetricsQueryHandler handler,
            CancellationToken ct) =>
        {
            var metrics = await handler.HandleAsync(cancellationToken: ct);
            return Results.Ok(metrics);
        });

        return endpoints;
    }
}
