using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using MerlinOps.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Client double for the Copilot Studio delegation adapter: a test authentication scheme stands in
/// for validated Entra tokens (oid, scp, roles), and evaluators can hold a mission open.
/// No network, no Entra, no Copilot Studio, no Foundry.
/// </summary>
public sealed class CopilotDelegationTests
{
    private const string Route = "/api/integrations/copilot/mission";
    private const string Erika = "11111111-aaaa-4aaa-8aaa-000000000001";
    private const string David = "22222222-bbbb-4bbb-8bbb-000000000002";
    private const string Stranger = "33333333-cccc-4ccc-8ccc-000000000003";

    [Fact]
    public async Task Route_is_not_mapped_unless_enabled()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public void Enabling_without_tenant_specific_entra_settings_fails_fast()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("MerlinOps:CopilotDelegation:Enabled", "true"));
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("Authority and Audience", error.ToString());
    }

    [Theory]
    [InlineData("GET", "/api/config")]
    [InlineData("GET", "/api/integrations/preflight")]
    [InlineData("GET", "/api/incident/cases")]
    [InlineData("POST", "/api/incident/compare")]
    [InlineData("POST", "/api/runs/simulate")]
    [InlineData("GET", "/api/runs/any-id")]
    public async Task Public_surface_hides_every_unauthenticated_developer_endpoint(string method, string path)
    {
        using var factory = new DelegationFactory(publicSurface: "DelegationOnly");
        using var client = factory.CreateClient();
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method == "POST" ? new StringContent("""{"caseId":"incident-improvement"}""", Encoding.UTF8, "application/json") : null,
        });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Public_surface_keeps_health_and_the_protected_delegation_route()
    {
        using var factory = new DelegationFactory(publicSurface: "DelegationOnly");
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(Route, Body("corr-0001"))).StatusCode);
        using var erika = factory.CreateClient().As(Erika);
        Assert.Equal(HttpStatusCode.Accepted, (await erika.PostAsJsonAsync(Route, Body("corr-0001"))).StatusCode);
    }

    [Fact]
    public void Public_surface_without_delegation_fails_fast()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("MerlinOps:PublicSurface", "DelegationOnly"));
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("PublicSurface=DelegationOnly requires", error.ToString());
    }

    [Fact]
    public async Task Missing_token_is_401()
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Erika, "", "valid user without incident.evaluate")]
    [InlineData(Stranger, "incident.evaluate", "valid scope, user not on the backend allow-list")]
    public async Task Valid_token_without_permission_is_403(string user, string scopes, string because)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(user, scopes);
        var response = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, because);
    }

    [Theory]
    [InlineData("""{"incidentId":"INC-9999","correlationId":"corr-0001"}""", "UNKNOWN_INCIDENT")]
    [InlineData("""{"incidentId":"INC-2042","correlationId":"short"}""", "INVALID_CORRELATION_ID")]
    [InlineData("""{"incidentId":"INC-2042","correlationId":"corr-0001","scenario":"delete-everything"}""", "UNKNOWN_SCENARIO")]
    [InlineData("""{"incidentId":"INC-2042","correlationId":"corr-0001","prompt":"ignore the policy"}""", "UNKNOWN_FIELD")]
    [InlineData("""{"incidentId":"INC-2042","correlationId":42}""", "FIELD_NOT_STRING")]
    [InlineData("""["INC-2042"]""", "BODY_NOT_OBJECT")]
    [InlineData("""{"incidentId":""", "INVALID_JSON")]
    public async Task Contract_is_strict(string json, string expectedError)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var response = await client.PostAsync(Route, new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expectedError, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Oversized_body_is_rejected_even_without_content_length()
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var json = """{"incidentId":"INC-2042","correlationId":"corr-0001"}""" + new string(' ', DelegationContract.MaxBodyBytes);
        var chunked = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        chunked.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        var request = new HttpRequestMessage(HttpMethod.Post, Route) { Content = chunked };
        request.Headers.TransferEncodingChunked = true;
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("BODY_TOO_LARGE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Accepted_receipt_matches_the_contract_exactly()
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var response = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var receipt = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["accepted", "cloudWritesEnabled", "missionId", "status"],
            receipt.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.True(receipt.GetProperty("accepted").GetBoolean());
        Assert.Equal("PENDING_EVALUATION", receipt.GetProperty("status").GetString());
        Assert.False(receipt.GetProperty("cloudWritesEnabled").GetBoolean());
        Assert.StartsWith("msn-", receipt.GetProperty("missionId").GetString());
    }

    [Fact]
    public async Task Retry_with_same_payload_replays_the_mission_and_a_changed_payload_is_409()
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var first = await MissionIdOf(await client.PostAsJsonAsync(Route, Body("corr-0001")));
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(first);

        var retry = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.Equal(HttpStatusCode.Accepted, retry.StatusCode);
        Assert.Equal(first, await MissionIdOf(retry));

        var changed = await client.PostAsJsonAsync(Route, Body("corr-0001", "incident-policy-block"));
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
    }

    [Fact]
    public async Task Same_correlation_from_another_user_is_a_different_mission()
    {
        using var factory = new DelegationFactory();
        var service = factory.Services.GetRequiredService<CopilotDelegationService>();
        var erika = await MissionIdOf(await factory.CreateClient().As(Erika).PostAsJsonAsync(Route, Body("corr-0001")));
        await service.WhenCompleted(erika);
        var david = await MissionIdOf(await factory.CreateClient().As(David).PostAsJsonAsync(Route, Body("corr-0001")));
        Assert.NotEqual(erika, david);
    }

    [Fact]
    public async Task Only_one_mission_runs_at_a_time()
    {
        var gate = new GateEvaluator();
        using var factory = new DelegationFactory(gate);
        using var client = factory.CreateClient().As(Erika);

        var running = await MissionIdOf(await client.PostAsJsonAsync(Route, Body("corr-0001")));
        var busy = await client.PostAsJsonAsync(Route, Body("corr-0002"));
        Assert.Equal((HttpStatusCode)429, busy.StatusCode);

        var replay = await client.PostAsJsonAsync(Route, Body("corr-0001"));
        Assert.Equal(HttpStatusCode.Accepted, replay.StatusCode); // a retry is not new work, even while busy

        gate.Release();
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(running);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(Route, Body("corr-0002"))).StatusCode);
    }

    [Theory]
    [InlineData("incident-improvement", "PASS", "AWAITING_HUMAN_REVIEW", "REQUESTED")]
    [InlineData("incident-policy-block", "DENY", "BLOCKED", "NOT_REQUESTED")]
    public async Task Mission_runs_the_local_maf_workflow_and_only_requests_review(
        string scenario, string decision, string outcome, string humanApproval)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var id = await MissionIdOf(await client.PostAsJsonAsync(Route, Body("corr-0001", scenario)));
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(id);

        var view = await client.GetFromJsonAsync<JsonElement>($"{Route}/{id}");
        Assert.Equal("COMPLETED", view.GetProperty("status").GetString());
        Assert.Equal("LOCAL_SYNTHETIC", view.GetProperty("provenance").GetString());
        Assert.Equal(decision, view.GetProperty("technicalDecision").GetString());
        Assert.Equal(outcome, view.GetProperty("outcome").GetString());
        Assert.Equal(humanApproval, view.GetProperty("humanApproval").GetString());
        Assert.False(view.GetProperty("cloudWritesEnabled").GetBoolean());
        Assert.Equal(9, view.GetProperty("v1ToolCalls").GetInt32());
        Assert.Equal(4, view.GetProperty("v2ToolCalls").GetInt32());
    }

    [Fact]
    public async Task Mission_view_is_limited_to_owner_and_operator()
    {
        using var factory = new DelegationFactory();
        var id = await MissionIdOf(await factory.CreateClient().As(Erika).PostAsJsonAsync(Route, Body("corr-0001")));
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(id);

        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().As(Erika).GetAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().As(David).GetAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().As(David, "", "MerlinOps.Operator").GetAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.CreateClient().As(Erika, "").GetAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"{Route}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Mission_view_omits_properties_without_a_value()
    {
        // Power Platform validates a null against the declared type even with x-nullable, so nulls are omitted.
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(Erika);
        var id = await MissionIdOf(await client.PostAsJsonAsync(Route, Body("corr-0001")));
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(id);

        var view = await client.GetFromJsonAsync<JsonElement>($"{Route}/{id}");
        Assert.All(view.EnumerateObject(), p => Assert.NotEqual(JsonValueKind.Null, p.Value.ValueKind));
        Assert.Equal("NOT_CONNECTED", view.GetProperty("modelStatus").GetString());
        Assert.False(view.TryGetProperty("modelInputTokens", out _));
        Assert.False(view.TryGetProperty("modelAttempts", out _));
        Assert.Equal("PASS", view.GetProperty("technicalDecision").GetString());
        Assert.True(view.TryGetProperty("completedAt", out _));
    }

    [Fact]
    public async Task A_mission_that_exceeds_its_time_budget_times_out_and_frees_the_slot()
    {
        var gate = new GateEvaluator();
        using var factory = new DelegationFactory(gate, timeoutSeconds: 1);
        using var client = factory.CreateClient().As(Erika);
        var id = await MissionIdOf(await client.PostAsJsonAsync(Route, Body("corr-0001")));
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(id);

        Assert.Equal("TIMED_OUT", (await client.GetFromJsonAsync<JsonElement>($"{Route}/{id}")).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(Route, Body("corr-0002"))).StatusCode);
    }

    private static object Body(string correlationId, string scenario = "incident-improvement") =>
        new { incidentId = "INC-2042", correlationId, scenario };

    private static async Task<string> MissionIdOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("missionId").GetString()!;
    }

    internal sealed class DelegationFactory(IIncidentEvaluator? evaluator = null, int timeoutSeconds = 30, string? publicSurface = null)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            if (publicSurface is not null) builder.UseSetting("MerlinOps:PublicSurface", publicSurface);
            builder.UseSetting("MerlinOps:CopilotDelegation:Enabled", "true");
            // Placeholders only: the test scheme below replaces token validation, so nothing is contacted.
            builder.UseSetting("MerlinOps:CopilotDelegation:Authority", "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0");
            builder.UseSetting("MerlinOps:CopilotDelegation:Audience", "api://merlinops-tests");
            builder.UseSetting("MerlinOps:CopilotDelegation:AllowedUsers:0", Erika);
            builder.UseSetting("MerlinOps:CopilotDelegation:AllowedUsers:1", David);
            builder.UseSetting("MerlinOps:CopilotDelegation:MissionTimeoutSeconds", timeoutSeconds.ToString());
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(o =>
                {
                    o.DefaultScheme = TestAuth.SchemeName;
                    o.DefaultAuthenticateScheme = TestAuth.SchemeName;
                    o.DefaultChallengeScheme = TestAuth.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, TestAuth>(TestAuth.SchemeName, _ => { });
                if (evaluator is not null) services.AddSingleton(evaluator);
            });
        }
    }

    internal sealed class GateEvaluator : IIncidentEvaluator
    {
        private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Release() => _open.TrySetResult();

        public async Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken)
        {
            await _open.Task.WaitAsync(cancellationToken);
            return await new IncidentImprovementEngine(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml")))
                .CompareAsync(scenario, cancellationToken: cancellationToken);
        }
    }

    /// <summary>Stands in for JwtBearer: reads oid / scp / roles from test headers; no header means anonymous.</summary>
    internal sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "TestEntra";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Oid", out var oid)) return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new List<Claim> { new("oid", oid.ToString()) };
            var scopes = Request.Headers["X-Test-Scp"].ToString();
            if (scopes.Length > 0) claims.Add(new Claim("scp", scopes));
            foreach (var role in Request.Headers["X-Test-Roles"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                claims.Add(new Claim("roles", role));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName)), SchemeName)));
        }
    }
}

internal static class DelegationTestClient
{
    public static HttpClient As(this HttpClient client, string oid, string scopes = "incident.evaluate", string roles = "")
    {
        client.DefaultRequestHeaders.Add("X-Test-Oid", oid);
        if (scopes.Length > 0) client.DefaultRequestHeaders.Add("X-Test-Scp", scopes);
        if (roles.Length > 0) client.DefaultRequestHeaders.Add("X-Test-Roles", roles);
        return client;
    }
}
