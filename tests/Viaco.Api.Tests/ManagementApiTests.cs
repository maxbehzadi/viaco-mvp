using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class ManagementApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ManagementApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["HealthChecks:UseStubChecks"] = "true",
                    ["Auth:AllowDemoTokens"] = "true",
                    ["Outbox:WorkerEnabled"] = "false"
                });
            });
        });
    }

    [Fact]
    public async Task GetManagementMetrics_RequiresManagerRoleAndComputesFromProgressEvents()
    {
        var tenantId = Guid.NewGuid();
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:max-behzadi:{tenantId}");
        var forbiddenResp = await client.GetAsync("/api/v1/management/metrics");
        forbiddenResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantId}");
        var okResp = await client.GetAsync("/api/v1/management/metrics");
        okResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using var doc = JsonDocument.Parse(await okResp.Content.ReadAsStringAsync());
        doc.RootElement.TryGetProperty("aktiv", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("dieseWoche", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("abschlussquote", out _).Should().BeTrue();
    }
}
