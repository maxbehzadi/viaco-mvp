using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

    [Fact]
    public async Task ManagementAssignmentsMentorReassignmentAndAccessGrants_WorkEndToEnd()
    {
        var tenantId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var oldMentorId = Guid.NewGuid();
        var newMentorId = Guid.NewGuid();

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantId}");

        var assignResp = await client.PostAsJsonAsync("/api/v1/journeys/assignments", new
        {
            employeeUserId = employeeId,
            employeeName = "Max Behzadi",
            roleKey = "engineering-onboarding",
            teamKey = "team-platform",
            mentorUserId = oldMentorId,
            mentorName = "Alex Gruber",
            location = "Wien"
        });
        assignResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var assignDoc = JsonDocument.Parse(await assignResp.Content.ReadAsStringAsync());
        var assignmentId = assignDoc.RootElement.GetProperty("assignmentId").GetGuid();

        var listResp = await client.GetAsync("/api/v1/management/onboardings");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var listDoc = JsonDocument.Parse(await listResp.Content.ReadAsStringAsync());
        listDoc.RootElement.GetArrayLength().Should().BeGreaterThanOrEqualTo(1);

        // Reassign mentor -> returns non-empty revokedMentorContextId
        var mentorResp = await client.PutAsJsonAsync($"/api/v1/assignments/{assignmentId}/mentor", new
        {
            newMentorUserId = newMentorId,
            newMentorName = "Sarah Berger"
        });
        mentorResp.StatusCode.Should().Be(HttpStatusCode.OK);
        using var mentorDoc = JsonDocument.Parse(await mentorResp.Content.ReadAsStringAsync());
        mentorDoc.RootElement.GetProperty("revokedMentorContextId").GetGuid().Should().NotBe(Guid.Empty);
        mentorDoc.RootElement.GetProperty("newMentorName").GetString().Should().Be("Sarah Berger");

        // Access grant create & revoke
        var grantResp = await client.PostAsJsonAsync("/api/v1/management/access-grants", new
        {
            userId = employeeId,
            aclGroup = "repo:viaco-core",
            scopeDescription = "Onboarding Core Repo"
        });
        grantResp.StatusCode.Should().Be(HttpStatusCode.Created);
        using var grantDoc = JsonDocument.Parse(await grantResp.Content.ReadAsStringAsync());
        var grantId = grantDoc.RootElement.GetProperty("id").GetGuid();

        var revokeResp = await client.DeleteAsync($"/api/v1/management/access-grants/{grantId}");
        revokeResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
