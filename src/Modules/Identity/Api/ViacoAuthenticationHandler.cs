using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Viaco.Modules.Identity.Application.Auth;
using Viaco.Shared.Tenancy;

namespace Viaco.Modules.Identity.Api;

public sealed class ViacoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration,
    IClaimsContextExtractor claimsExtractor,
    MutableTenantContext mutableTenantContext)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ViacoBearer";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var token = authHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult(AuthenticateResult.Fail("Empty bearer token."));
        }

        ClaimsPrincipal? principal = null;
        var allowDemo = configuration.GetValue("Auth:AllowDemoTokens", true);

        if (allowDemo && DemoPersonaDirectory.TryCreateDemoPrincipal(token, out var demoPrincipal))
        {
            principal = demoPrincipal;
        }
        else if (TryValidateHs256Jwt(token, configuration["Auth:JwtSigningKey"], out var jwtPrincipal))
        {
            principal = jwtPrincipal;
        }

        if (principal is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));
        }

        try
        {
            var snapshot = claimsExtractor.Extract(principal);
            mutableTenantContext.Set(snapshot);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Task.FromResult(AuthenticateResult.Fail(ex.Message));
        }
    }

    private static bool TryValidateHs256Jwt(string token, string? signingKey, out ClaimsPrincipal? principal)
    {
        principal = null;
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            return false;
        }

        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            return false;
        }

        try
        {
            var signingInput = Encoding.UTF8.GetBytes($"{segments[0]}.{segments[1]}");
            var expectedSig = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), signingInput);
            var actualSig = DecodeBase64Url(segments[2]);
            if (!CryptographicOperations.FixedTimeEquals(expectedSig, actualSig))
            {
                return false;
            }

            var headerJson = Encoding.UTF8.GetString(DecodeBase64Url(segments[0]));
            using var headerDoc = JsonDocument.Parse(headerJson);
            if (!headerDoc.RootElement.TryGetProperty("alg", out var algProp) ||
                !string.Equals(algProp.GetString(), "HS256", StringComparison.Ordinal))
            {
                return false;
            }

            var payloadJson = Encoding.UTF8.GetString(DecodeBase64Url(segments[1]));
            using var payloadDoc = JsonDocument.Parse(payloadJson);
            var root = payloadDoc.RootElement;

            if (root.TryGetProperty("exp", out var expProp) && expProp.TryGetInt64(out var expUnix))
            {
                if (DateTimeOffset.FromUnixTimeSeconds(expUnix) <= DateTimeOffset.UtcNow)
                {
                    return false;
                }
            }

            var claims = new List<Claim>();
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        claims.Add(new Claim(prop.Name, item.ToString()));
                    }
                }
                else
                {
                    claims.Add(new Claim(prop.Name, prop.Value.ToString()));
                }
            }

            principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static byte[] DecodeBase64Url(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }
}
