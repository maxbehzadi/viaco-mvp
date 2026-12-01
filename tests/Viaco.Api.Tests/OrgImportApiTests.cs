using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class OrgImportApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrgImportApiTests(WebApplicationFactory<Program> factory)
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
    public async Task StageAndDiffOrgImport_EnforcesManagerRoleAndTenantIsolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        using var client = _factory.CreateClient();

        // NewHire cannot stage org imports
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:max-behzadi:{tenantA}");
        var forbiddenResp = await client.PostAsJsonAsync("/api/v1/org/imports", new
        {
            sourceName = "demo-import",
            entities = new[] { new { entityType = "Team", externalKey = "team-x", name = "Team X" } },
            relations = Array.Empty<object>()
        });
        forbiddenResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Manager in Tenant A stages import
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantA}");
        var stageResp = await client.PostAsJsonAsync("/api/v1/org/imports", new
        {
            sourceName = "demo-import",
            entities = new[] { new { entityType = "Team", externalKey = "team-x", name = "Team X" } },
            relations = Array.Empty<object>()
        });
        stageResp.StatusCode.Should().Be(HttpStatusCode.Created);

        using var stageDoc = JsonDocument.Parse(await stageResp.Content.ReadAsStringAsync());
        var batchId = stageDoc.RootElement.GetProperty("id").GetGuid();

        var diffResp = await client.GetAsync($"/api/v1/org/imports/{batchId}/diff");
        diffResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var diffDoc = JsonDocument.Parse(await diffResp.Content.ReadAsStringAsync());
        diffDoc.RootElement.GetProperty("added").GetArrayLength().Should().Be(1);

        // Manager in Tenant B cannot read Tenant A's import diff
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantB}");
        var crossTenantResp = await client.GetAsync($"/api/v1/org/imports/{batchId}/diff");
        crossTenantResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Manager in Tenant A publishes the staged batch
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantA}");
        var publishResp = await client.PostAsync($"/api/v1/org/imports/{batchId}/publish", null);
        publishResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Re-publishing returns 409 Conflict
        var republishResp = await client.PostAsync($"/api/v1/org/imports/{batchId}/publish", null);
        republishResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Demo seed endpoint seeds VIACO org for tenant
        var seedResp = await client.PostAsync("/api/v1/org/seed-demo", null);
        seedResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
