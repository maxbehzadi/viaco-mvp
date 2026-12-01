using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Knowledge.Application.Captures;
using Viaco.Modules.Knowledge.Infrastructure;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Knowledge.Api;

public static class KnowledgeModule
{
    public const string ModuleName = "Knowledge";

    public static IServiceCollection AddKnowledgeModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var connectionString = configuration?.GetConnectionString("DefaultConnection");
        var usePostgres = configuration?.GetValue("Database:UsePostgres", false) ?? false;

        services.AddDbContext<KnowledgeDbContext>((sp, options) =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
                options.AddInterceptors(sp.GetRequiredService<TenantRlsConnectionInterceptor>());
            }
            else
            {
                options.UseInMemoryDatabase("viaco-knowledge");
            }
        });

        services.AddScoped<IKnowledgeDataStore>(sp => sp.GetRequiredService<KnowledgeDbContext>());
        services.AddScoped<CreateCaptureSessionHandler>();
        services.AddScoped<GetCaptureSessionQueryHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var captures = endpoints.MapGroup("/api/v1/captures").RequireAuthorization();

        captures.MapPost("/", async (
            HttpRequest httpRequest,
            CreateCaptureRequest request,
            CreateCaptureSessionHandler handler,
            CancellationToken ct) =>
        {
            var headerKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
            var effectiveRequest = string.IsNullOrWhiteSpace(headerKey)
                ? request
                : request with { IdempotencyKey = headerKey };

            var result = await handler.HandleAsync(effectiveRequest, ct);
            return result.CreatedNew
                ? Results.Created($"/api/v1/captures/{result.CaptureId}", result)
                : Results.Ok(result);
        });

        captures.MapGet("/{id:guid}", async (
            Guid id,
            GetCaptureSessionQueryHandler handler,
            CancellationToken ct) =>
        {
            var detail = await handler.HandleAsync(id, ct);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });

        return endpoints;
    }
}
