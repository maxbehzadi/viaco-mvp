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

    [Fact]
    public async Task VoiceIntentAndTranscriptEndpoint_RequiresConsentAndPurgesAudioOnConfirm()
    {
        var tenantA = Guid.NewGuid();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:alex-gruber:{tenantA}");

        var createResp = await client.PostAsJsonAsync("/api/v1/captures", new
        {
            channel = "Voice",
            rawText = "",
            idempotencyKey = $"voice-{Guid.NewGuid()}",
            productKey = "prod-viaco-platform"
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
        var captureId = createDoc.RootElement.GetProperty("captureId").GetGuid();

        var noConsentResp = await client.PostAsJsonAsync($"/api/v1/captures/{captureId}/voice-intent", new
        {
            fileName = "memo.webm",
            contentType = "audio/webm",
            voiceConsentGranted = false,
            durationSeconds = 12
        });
        noConsentResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var intentResp = await client.PostAsJsonAsync($"/api/v1/captures/{captureId}/voice-intent", new
        {
            fileName = "memo.webm",
            contentType = "audio/webm",
            voiceConsentGranted = true,
            durationSeconds = 12
        });
        intentResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var confirmResp = await client.PostAsJsonAsync($"/api/v1/captures/{captureId}/transcript", new
        {
            editedTranscript = "Korrigiertes Transkript: OAuth Token Refresh Race Condition behoben."
        });
        confirmResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var confirmDoc = JsonDocument.Parse(await confirmResp.Content.ReadAsStringAsync());
        confirmDoc.RootElement.GetProperty("state").GetString().Should().Be("SUBMITTED");
        confirmDoc.RootElement.GetProperty("audioBlobPurged").GetBoolean().Should().BeTrue();

        var extractResp = await client.PostAsync($"/api/v1/captures/{captureId}/extract", null);
        extractResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var extractDoc = JsonDocument.Parse(await extractResp.Content.ReadAsStringAsync());
        extractDoc.RootElement.GetProperty("state").GetString().Should().Be("TRIAGED");
        extractDoc.RootElement.GetProperty("evidenceSpans").GetArrayLength().Should().BeGreaterThan(0);

        var proposalId = extractDoc.RootElement.GetProperty("proposalId").GetGuid();

        // Distinct reviewer approves & publishes
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantA}");
        var approveResp = await client.PostAsJsonAsync($"/api/v1/knowledge/proposals/{proposalId}/approve", new
        {
            stepKeys = new[] { "step-6-technical" }
        });
        approveResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var approveDoc = JsonDocument.Parse(await approveResp.Content.ReadAsStringAsync());
        approveDoc.RootElement.GetProperty("status").GetString().Should().Be("PUBLISHED");
        approveDoc.RootElement.GetProperty("revisionNo").GetInt32().Should().Be(1);
    }
}
