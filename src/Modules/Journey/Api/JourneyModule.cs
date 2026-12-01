using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viaco.Modules.Journey.Application.Templates;
using Viaco.Modules.Journey.Infrastructure;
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
        services.AddScoped<CreateDefaultJourneyTemplateHandler>();
        services.AddScoped<BindStepToRevisionHandler>();

        return services;
    }

    public static IEndpointRouteBuilder MapJourneyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
