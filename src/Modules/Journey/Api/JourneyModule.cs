using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Viaco.Modules.Journey.Api;

public static class JourneyModule
{
    public const string ModuleName = "Journey";

    public static IServiceCollection AddJourneyModule(this IServiceCollection services)
    {
        return services;
    }

    public static IEndpointRouteBuilder MapJourneyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
