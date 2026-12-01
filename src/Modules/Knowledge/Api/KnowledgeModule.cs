using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Viaco.Modules.Knowledge.Api;

public static class KnowledgeModule
{
    public const string ModuleName = "Knowledge";

    public static IServiceCollection AddKnowledgeModule(this IServiceCollection services)
    {
        return services;
    }

    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
