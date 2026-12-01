using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Viaco.Api.Health;

public sealed class HttpEndpointHealthCheck(
    IHttpClientFactory httpClientFactory,
    IOptions<DependencyHealthOptions> options,
    string serviceName,
    string? baseEndpoint,
    string healthPath) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (options.Value.UseStubChecks)
        {
            return HealthCheckResult.Healthy($"{serviceName} stub check enabled.");
        }

        if (string.IsNullOrWhiteSpace(baseEndpoint) || !Uri.TryCreate(baseEndpoint, UriKind.Absolute, out var baseUri))
        {
            return HealthCheckResult.Unhealthy($"{serviceName} endpoint is not configured.");
        }

        try
        {
            using var client = httpClientFactory.CreateClient("HealthChecks");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.Value.TimeoutSeconds));

            var targetUri = new Uri(baseUri, healthPath);
            using var response = await client.GetAsync(targetUri, cancellationToken);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"{serviceName} is reachable.")
                : HealthCheckResult.Unhealthy($"{serviceName} returned HTTP {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"{serviceName} health check failed.", ex);
        }
    }
}
