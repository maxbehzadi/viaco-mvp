using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Journey.Application.Mentor;
using Viaco.Modules.Journey.Application.Progress;
using Viaco.Modules.Journey.Application.Technical;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Domain;
using Viaco.Modules.Journey.Infrastructure;
using Viaco.Shared.Journey;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Journey.Api;

public static class JourneyModule
{
    public const string ModuleName = "Journey";

    public static IServiceCollection AddJourneyModule(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var connectionString = configuration?.GetConnectionString("DefaultConnection");
        var usePostgres = configuration?.GetValue("Database:UsePostgres", false) ?? false;

        services.AddDbContext<JourneyDbContext>((sp, options) =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
                options.AddInterceptors(sp.GetRequiredService<TenantRlsConnectionInterceptor>());
            }
            else
            {
                options.UseInMemoryDatabase("viaco-journey");
            }
        });

        services.AddScoped<IJourneyDataStore>(sp => sp.GetRequiredService<JourneyDbContext>());
        services.AddScoped<IProgressEventReadStore, ProgressEventReadStore>();
        services.AddScoped<CreateDefaultJourneyTemplateHandler>();
        services.AddScoped<BindStepToRevisionHandler>();
        services.AddScoped<AssignJourneyHandler>();
        services.AddScoped<GetMyJourneyHandler>();
        services.AddScoped<CompleteJourneyStepHandler>();
        services.AddScoped<GetStep6TechnicalIntroQueryHandler>();
        services.AddSingleton<IMentorLlmAdapter, MockMentorLlmAdapter>();
        services.AddScoped<AskAiMentorHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapJourneyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/journey").RequireAuthorization();

        group.MapGet("/current", async (GetMyJourneyHandler handler, CancellationToken ct) =>
        {
            var view = await handler.HandleAsync(ct);
            return view is null ? Results.NotFound() : Results.Ok(view);
        });

        group.MapPost("/steps/{key}/complete", async (
            string key,
            CompleteJourneyStepHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var result = await handler.HandleAsync(key, ct);
                return Results.Ok(result);
            }
            catch (Exception ex) when (ex is PrerequisiteNotMetException or ArgumentException)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapGet("/steps/step-6-technical/details", async (
            GetStep6TechnicalIntroQueryHandler handler,
            CancellationToken ct) =>
        {
            var details = await handler.HandleAsync(ct);
            return Results.Ok(details);
        });

        group.MapPost("/mentor/ask", async (
            AskMentorRequest request,
            AskAiMentorHandler handler,
            CancellationToken ct) =>
        {
            try
            {
                var response = await handler.HandleAsync(request, ct);
                return Results.Ok(response);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        return endpoints;
    }
}
