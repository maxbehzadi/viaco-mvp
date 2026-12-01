using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class HealthCheckEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthCheckEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["HealthChecks:UseStubChecks"] = "true"
                });
            });
        });
    }

    [Fact]
    public async Task GetHealthLive_ReturnsOkWithHealthyJsonStatus()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(payload);
        doc.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task GetHealthReady_ReturnsOkWithPostgresQdrantAndMinioChecks()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(payload);
        doc.RootElement.GetProperty("status").GetString().Should().Be("Healthy");

        var checkNames = doc.RootElement.GetProperty("checks")
            .EnumerateArray()
            .Select(c => c.GetProperty("name").GetString())
            .ToArray();

        checkNames.Should().Contain(new[] { "postgres", "qdrant", "minio" });
    }

    [Fact]
    public async Task GetHealth_ReturnsOkWithAllDependencyChecks()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(payload);
        doc.RootElement.GetProperty("status").GetString().Should().Be("Healthy");

        var checkNames = doc.RootElement.GetProperty("checks")
            .EnumerateArray()
            .Select(c => c.GetProperty("name").GetString())
            .ToArray();

        checkNames.Should().Contain(new[] { "postgres", "qdrant", "minio" });
    }

    [Fact]
    public async Task GetHealthReady_WhenDependenciesUnreachable_ReturnsServiceUnavailableWhileLiveRemainsHealthy()
    {
        using var unreachableFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["HealthChecks:UseStubChecks"] = "false",
                    ["HealthChecks:TimeoutSeconds"] = "1",
                    ["ConnectionStrings:DefaultConnection"] = "Host=127.0.0.1;Port=1;Database=viaco;Username=viaco;Password=viaco;Timeout=1",
                    ["Qdrant:Endpoint"] = "http://127.0.0.1:1",
                    ["Minio:Endpoint"] = "http://127.0.0.1:1"
                });
            });
        });

        using var client = unreachableFactory.CreateClient();

        var liveResponse = await client.GetAsync("/health/live");
        liveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var readyResponse = await client.GetAsync("/health/ready");
        readyResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var payload = await readyResponse.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(payload);
        doc.RootElement.GetProperty("status").GetString().Should().Be("Unhealthy");
    }

    [Fact]
    public async Task GetWeatherForecast_TemplateEndpointIsRemoved()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/weatherforecast");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
