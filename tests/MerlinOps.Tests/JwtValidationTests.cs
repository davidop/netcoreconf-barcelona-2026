using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Negative tests for the production JwtBearer pipeline (issue #2). Unlike CopilotDelegationTests, which swap in
/// a header-based scheme, these keep Program.cs's real JwtBearer handler with its Authority and Audience. The only
/// test seam is the OpenID configuration: a static one with a locally generated signing key, so nothing contacts
/// Entra. Every token is minted here; none is real.
/// </summary>
public sealed class JwtValidationTests
{
    private const string Route = "/api/integrations/copilot/mission";
    private const string Tenant = "00000000-0000-0000-0000-000000000000";
    private const string OtherTenant = "99999999-9999-4999-8999-999999999999";
    private const string Issuer = $"https://login.microsoftonline.com/{Tenant}/v2.0";
    private const string Audience = "api://merlinops-tests";
    private const string Erika = "11111111-aaaa-4aaa-8aaa-000000000001";
    private const string Stranger = "33333333-cccc-4ccc-8ccc-000000000003";

    private static readonly RsaSecurityKey TrustedKey = NewKey("trusted");
    private static readonly RsaSecurityKey UntrustedKey = NewKey("untrusted");

    [Fact]
    public async Task Well_formed_token_from_an_allowed_user_is_accepted()
    {
        // Positive control: without it, every 401 below could just mean the harness is broken.
        var response = await PostWith(Mint());
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong-audience")]
    [InlineData("other-tenant-issuer")]
    [InlineData("expired")]
    [InlineData("not-yet-valid")]
    [InlineData("untrusted-signing-key")]
    [InlineData("unsigned")]
    [InlineData("garbage")]
    public async Task Invalid_tokens_are_401(string defect)
    {
        var token = defect switch
        {
            "wrong-audience" => Mint(audience: "api://someone-else"),
            "other-tenant-issuer" => Mint(issuer: $"https://login.microsoftonline.com/{OtherTenant}/v2.0"),
            "expired" => Mint(notBefore: DateTime.UtcNow.AddHours(-2), expires: DateTime.UtcNow.AddHours(-1)),
            "not-yet-valid" => Mint(notBefore: DateTime.UtcNow.AddHours(1), expires: DateTime.UtcNow.AddHours(2)),
            "untrusted-signing-key" => Mint(key: UntrustedKey),
            "unsigned" => new JsonWebTokenHandler().CreateToken(Descriptor(signing: null)),
            _ => "not.a.jwt",
        };
        var response = await PostWith(token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Erika, "", "valid token without incident.evaluate")]
    [InlineData(Erika, "incident.read", "valid token with another scope")]
    [InlineData(Stranger, "incident.evaluate", "valid token, user not on the backend allow-list")]
    public async Task Valid_tokens_without_permission_are_403(string oid, string scopes, string because)
    {
        var response = await PostWith(Mint(oid: oid, scopes: scopes));
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{because}: got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task App_only_token_with_the_operator_role_cannot_submit_a_mission()
    {
        // An application permission is not a delegated user: no scp, so no mission.
        var response = await PostWith(Mint(scopes: "", roles: ["MerlinOps.Operator"]));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostWith(string token)
    {
        using var factory = new JwtFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.PostAsJsonAsync(Route, new { incidentId = "INC-2042", correlationId = "corr-jwt-0001", scenario = "incident-improvement" });
    }

    private static string Mint(
        string oid = Erika, string scopes = "incident.evaluate", string[]? roles = null,
        string issuer = Issuer, string audience = Audience, RsaSecurityKey? key = null,
        DateTime? notBefore = null, DateTime? expires = null) =>
        new JsonWebTokenHandler().CreateToken(Descriptor(
            new SigningCredentials(key ?? TrustedKey, SecurityAlgorithms.RsaSha256),
            oid, scopes, roles, issuer, audience, notBefore, expires));

    private static SecurityTokenDescriptor Descriptor(
        SigningCredentials? signing, string oid = Erika, string scopes = "incident.evaluate", string[]? roles = null,
        string issuer = Issuer, string audience = Audience, DateTime? notBefore = null, DateTime? expires = null)
    {
        var claims = new List<Claim> { new("oid", oid), new("tid", Tenant), new("sub", oid) };
        if (scopes.Length > 0) claims.Add(new Claim("scp", scopes));
        foreach (var role in roles ?? []) claims.Add(new Claim("roles", role));
        var nbf = notBefore ?? DateTime.UtcNow.AddMinutes(-1);
        return new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = nbf,
            NotBefore = nbf,
            Expires = expires ?? DateTime.UtcNow.AddMinutes(30),
            SigningCredentials = signing,
        };
    }

    private static RsaSecurityKey NewKey(string kid) => new(RSA.Create(2048)) { KeyId = kid };

    private sealed class JwtFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("MerlinOps:CopilotDelegation:Enabled", "true");
            builder.UseSetting("MerlinOps:CopilotDelegation:Authority", Issuer);
            builder.UseSetting("MerlinOps:CopilotDelegation:Audience", Audience);
            builder.UseSetting("MerlinOps:CopilotDelegation:AllowedUsers:0", Erika);
            builder.ConfigureTestServices(services =>
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    // Same handler and validation rules as production; only the key source is local.
                    var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                    configuration.SigningKeys.Add(TrustedKey);
                    options.Configuration = configuration;
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                    options.BackchannelHttpHandler = new NoNetworkHandler();
                }));
        }
    }

    /// <summary>Fails any metadata fetch, so a misconfigured seam cannot silently reach Entra.</summary>
    private sealed class NoNetworkHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException($"Unexpected network call to {request.RequestUri}");
    }
}
