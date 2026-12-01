using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

        // Step 6 details must return 403 Forbidden while prerequisites 2..5 are incomplete
        var lockedStep6 = await client.GetAsync("/api/v1/journey/steps/step-6-technical/details");
        lockedStep6.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        foreach (var key in new[] { "step-2-products", "step-3-partners", "step-4-culture", "step-5-team-org" })
        {
            var resp = await client.PostAsync($"/api/v1/journey/steps/{key}/complete", null);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var unlockedStep6 = await client.GetAsync("/api/v1/journey/steps/step-6-technical/details");
        unlockedStep6.StatusCode.Should().Be(HttpStatusCode.OK);
        using var step6Doc = JsonDocument.Parse(await unlockedStep6.Content.ReadAsStringAsync());
        step6Doc.RootElement.GetProperty("product").GetString().Should().Be("VIACO Platform");
        step6Doc.RootElement.GetProperty("codeReferences").GetArrayLength().Should().BeGreaterThan(0);

        // Mentor ask on locked step 7 returns 403 Forbidden
        var lockedAsk = await client.PostAsJsonAsync("/api/v1/journey/mentor/ask", new
        {
            stepKey = "step-7-handoff",
            question = "Was passiert im Abschluss?"
        });
        lockedAsk.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Mentor ask on unlocked step returns INSUFFICIENT_EVIDENCE when nothing indexed
        var unlockedAsk = await client.PostAsJsonAsync("/api/v1/journey/mentor/ask", new
        {
            stepKey = "step-1-company",
            question = "Gibt es Hinweise zur Historie?"
        });
        unlockedAsk.StatusCode.Should().Be(HttpStatusCode.OK);
        using var askDoc = JsonDocument.Parse(await unlockedAsk.Content.ReadAsStringAsync());
        askDoc.RootElement.GetProperty("status").GetString().Should().Be("INSUFFICIENT_EVIDENCE");
    }
}
