using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class KnowledgeCapturesApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public KnowledgeCapturesApiTests(WebApplicationFactory<Program> factory)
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
    public async Task PostCaptures_IsIdempotentAndIsolatedAcrossTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:alex-gruber:{tenantA}");

        var request = new
        {
            channel = "Text",
            rawText = "Fix Kafka consumer rebalance timeout by tuning max.poll.interval.ms.",
            idempotencyKey = $"idem-{Guid.NewGuid()}",
            productKey = "prod-viaco-platform"
        };

        var resp1 = await client.PostAsJsonAsync("/api/v1/captures", request);
        resp1.StatusCode.Should().Be(HttpStatusCode.Created);
        using var doc1 = JsonDocument.Parse(await resp1.Content.ReadAsStringAsync());
        var captureId = doc1.RootElement.GetProperty("captureId").GetGuid();
        doc1.RootElement.GetProperty("state").GetString().Should().Be("DRAFT");

        var resp2 = await client.PostAsJsonAsync("/api/v1/captures", request);
        resp2.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc2 = JsonDocument.Parse(await resp2.Content.ReadAsStringAsync());
        doc2.RootElement.GetProperty("captureId").GetGuid().Should().Be(captureId);

        // Tenant B cannot see Tenant A's capture
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:alex-gruber:{tenantB}");
        var crossTenantGet = await client.GetAsync($"/api/v1/captures/{captureId}");
        crossTenantGet.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
