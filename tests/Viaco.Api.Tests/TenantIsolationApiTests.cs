using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Viaco.Api.Tests;

public sealed class TenantIsolationApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TenantIsolationApiTests(WebApplicationFactory<Program> factory)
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
                    ["Auth:JwtSigningKey"] = "viaco-mvp-dev-signing-key-32bytes!"
                });
            });
        });
    }

    [Fact]
    public async Task GetIdentityMe_WithoutAuthorization_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/identity/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetIdentityMe_IgnoresSpoofedClientTenantAndUserHeaders()
    {
        var jwtTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var spoofedTenantId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var spoofedUserId = Guid.Parse("88888888-8888-8888-8888-888888888888");

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:max-behzadi:{jwtTenantId}");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", spoofedTenantId.ToString());
        client.DefaultRequestHeaders.Add("X-User-Id", spoofedUserId.ToString());

        var response = await client.GetAsync("/api/v1/identity/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("tenantId").GetGuid().Should().Be(jwtTenantId);
        doc.RootElement.GetProperty("tenantId").GetGuid().Should().NotBe(spoofedTenantId);
        doc.RootElement.GetProperty("userId").GetGuid().Should().NotBe(spoofedUserId);
        doc.RootElement.GetProperty("role").GetString().Should().Be("NewHire");
    }

    [Fact]
    public async Task ManagementAdminPing_EnforcesRolePolicyGuard()
    {
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:max-behzadi:{tenantId}");
        var newHireResp = await client.GetAsync("/api/v1/identity/manager-check");
        newHireResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"demo:michael-gruber:{tenantId}");
        var managerResp = await client.GetAsync("/api/v1/identity/manager-check");
        managerResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetIdentityMe_WithValidHs256Jwt_ExtractsClaimsAndIgnoresSpoofedHeaders()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var spoofedTenantId = Guid.NewGuid();
        var token = CreateSignedJwt(
            "viaco-mvp-dev-signing-key-32bytes!",
            tenantId,
            userId,
            "Engineer",
            ["repo:viaco-core", "team:platform"]);

        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Tenant-Id", spoofedTenantId.ToString());

        var response = await client.GetAsync("/api/v1/identity/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("tenantId").GetGuid().Should().Be(tenantId);
        doc.RootElement.GetProperty("userId").GetGuid().Should().Be(userId);
        doc.RootElement.GetProperty("role").GetString().Should().Be("Engineer");
    }

    private static string CreateSignedJwt(
        string signingKey,
        Guid tenantId,
        Guid userId,
        string role,
        string[] aclGroups)
    {
        var headerJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
        var payloadJson = JsonSerializer.Serialize(new
        {
            tenant_id = tenantId.ToString(),
            sub = userId.ToString(),
            role,
            acl_group = aclGroups,
            exp = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds()
        });

        var header = Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(headerJson));
        var payload = Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = System.Text.Encoding.UTF8.GetBytes($"{header}.{payload}");
        var sig = System.Security.Cryptography.HMACSHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(signingKey), signingInput);
        return $"{header}.{payload}.{Base64UrlEncode(sig)}";
    }

    private static string Base64UrlEncode(byte[] data)
        => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
