using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Viaco.Modules.Management.Api;

public static class ManagementModule
{
    public const string ModuleName = "Management";

    public static IServiceCollection AddManagementModule(this IServiceCollection services)
    {
        return services;
    }

    public static IEndpointRouteBuilder MapManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
