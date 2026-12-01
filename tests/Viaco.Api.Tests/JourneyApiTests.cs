using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class JourneyApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public JourneyApiTests(WebApplicationFactory<Program> factory)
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
    public async Task JourneyCurrentAndStepComplete_EnforcesPrerequisitesAndIdempotency()
    {
        var tenantId = Guid.NewGuid();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:max-behzadi:{tenantId}");

        var currentResp = await client.GetAsync("/api/v1/journey/current");
        currentResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var currentDoc = JsonDocument.Parse(await currentResp.Content.ReadAsStringAsync());
        currentDoc.RootElement.GetProperty("steps").GetArrayLength().Should().Be(7);

        // Completing Step 2 out of order returns 400 BadRequest
        var outOfOrder = await client.PostAsync("/api/v1/journey/steps/step-2-products/complete", null);
        outOfOrder.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Completing Step 1 twice is idempotent and unlocks Step 2
        var complete1 = await client.PostAsync("/api/v1/journey/steps/step-1-company/complete", null);
        complete1.StatusCode.Should().Be(HttpStatusCode.OK);
        var complete2 = await client.PostAsync("/api/v1/journey/steps/step-1-company/complete", null);
        complete2.StatusCode.Should().Be(HttpStatusCode.OK);

        using var doc2 = JsonDocument.Parse(await complete2.Content.ReadAsStringAsync());
        doc2.RootElement.GetProperty("completedCount").GetInt32().Should().Be(1);
        doc2.RootElement.GetProperty("unlockedNextStepKey").GetString().Should().Be("step-2-products");
    }
}
