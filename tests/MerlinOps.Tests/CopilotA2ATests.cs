using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MerlinOps.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Client double for the A2A adapter: JSON-RPC requests shaped like A2A 0.3 (what Learn shows Copilot Studio sending)
/// and A2A 1.0. The test scheme stands in for validated Entra tokens. No network, no Entra, no Copilot Studio.
/// </summary>
public sealed class CopilotA2ATests
{
    private const string Endpoint = CopilotA2A.Prefix;
    private const string BaseUrl = "https://merlinops.example.test";
    private const string Erika = "11111111-aaaa-4aaa-8aaa-000000000001";
    private const string Stranger = "33333333-cccc-4ccc-8ccc-000000000003";
    private const string Canary = "CANARY-chat-history-7f3a";
    private const string Improve = "Evalúa INC-2042 con el escenario incident-improvement";

    [Fact]
    public async Task Routes_are_not_mapped_unless_a2a_is_enabled()
    {
        using var factory = new A2AFactory(a2aEnabled: false);
        using var client = factory.CreateClient().As(Erika);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Endpoint + "/.well-known/agent-card.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync(Endpoint, Rpc(Send03("msg-0001", Improve)))).StatusCode);
    }

    [Fact]
    public void A2A_without_delegation_fails_fast()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("MerlinOps:CopilotDelegation:A2AEnabled", "true");
            b.UseSetting("MerlinOps:CopilotDelegation:A2APublicBaseUrl", BaseUrl);
        });
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("A2AEnabled requires", error.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://merlinops.example.test")]
    [InlineData("https://merlinops.example.test/api")]
    [InlineData("https://merlinops.example.test/?x=1")]
    public void A2A_needs_an_https_base_url(string baseUrl)
    {
        using var factory = new A2AFactory(baseUrl: baseUrl);
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("A2APublicBaseUrl", error.ToString());
    }

    [Theory]
    [InlineData("https://merlinops.example.test", null)]
    [InlineData("https://merlinops.example.test/", null)]
    [InlineData("http://localhost:5080", null)]
    [InlineData("http://127.0.0.1:5080", null)]
    [InlineData("ftp://merlinops.example.test", "must use HTTPS (plain HTTP only on loopback).")]
    public void Base_url_validation(string value, string? expected) =>
        Assert.Equal(expected, CopilotA2A.ValidatePublicBaseUrl(value));

    [Theory]
    [InlineData("/.well-known/agent-card.json")]
    [InlineData("/.well-known/agent.json")]
    public async Task Card_is_public_on_both_paths_and_advertises_only_the_endpoint(string path)
    {
        using var factory = new A2AFactory(publicSurface: "DelegationOnly");
        using var client = factory.CreateClient();
        var response = await client.GetAsync(Endpoint + path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        var card = JsonDocument.Parse(raw).RootElement;

        Assert.Equal("MerlinOps", card.GetProperty("name").GetString());
        Assert.Equal(BaseUrl + Endpoint, card.GetProperty("url").GetString());
        Assert.Equal("0.3.0", card.GetProperty("protocolVersion").GetString());
        Assert.Equal("JSONRPC", card.GetProperty("preferredTransport").GetString());
        Assert.Equal(["1.0", "0.3"], card.GetProperty("supportedInterfaces").EnumerateArray()
            .Select(i => i.GetProperty("protocolVersion").GetString()!).ToArray());
        Assert.All(card.GetProperty("supportedInterfaces").EnumerateArray(), i =>
        {
            Assert.Equal(BaseUrl + Endpoint, i.GetProperty("url").GetString());
            Assert.Equal("JSONRPC", i.GetProperty("protocolBinding").GetString());
        });
        Assert.False(card.GetProperty("capabilities").GetProperty("streaming").GetBoolean());
        var description = card.GetProperty("description").GetString()!;
        Assert.InRange(description.Length, 30, 1000); // the Copilot Studio wizard's limits
        Assert.Contains("LOCAL + SYNTHETIC", description);
        Assert.Contains("identificador de escenario", description);
        var skill = card.GetProperty("skills")[0];
        Assert.All(IncidentImprovementEngine.Cases, c => Assert.Contains(c, skill.GetProperty("description").GetString()));
        Assert.All(skill.GetProperty("examples").EnumerateArray(), e =>
            Assert.Contains(IncidentImprovementEngine.Cases, c => e.GetString()!.Contains(c)));
        // Nothing tenant-specific: no authority, tenant or audience.
        Assert.DoesNotContain("login.microsoftonline.com", raw);
        Assert.DoesNotContain("api://", raw);
    }

    [Fact]
    public async Task Anonymous_callers_are_challenged()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(Endpoint, Rpc(Send03("msg-0001", Improve)))).StatusCode);
    }

    [Theory]
    [InlineData(Erika, "another.scope")]
    [InlineData(Stranger, "incident.evaluate")]
    public async Task Callers_without_the_scope_or_off_the_allow_list_are_forbidden(string oid, string scopes)
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(oid, scopes);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(Endpoint, Rpc(Send03("msg-0001", Improve)))).StatusCode);
    }

    [Fact]
    public async Task A2A_03_message_send_returns_the_decision_as_an_agent_message()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var reply = await Post(client, Send03("msg-0001", Improve, id: 7, contextId: "ctx-123"));

        Assert.Equal(7, reply.GetProperty("id").GetInt32());
        var message = reply.GetProperty("result");
        Assert.Equal("message", message.GetProperty("kind").GetString());
        Assert.Equal("agent", message.GetProperty("role").GetString());
        Assert.Equal("ctx-123", message.GetProperty("contextId").GetString());
        var part = message.GetProperty("parts")[0];
        Assert.Equal("text", part.GetProperty("kind").GetString());
        var text = part.GetProperty("text").GetString()!;
        Assert.Contains("escenario incident-improvement", text);
        Assert.Contains("Decisión técnica: PASS", text);
        Assert.Contains("Aprobación humana: REQUESTED", text);
        Assert.Contains("Un PASS técnico no es una aprobación", text);
        Assert.Contains("LOCAL + SYNTHETIC", text);
        Assert.Equal("COMPLETED", message.GetProperty("metadata").GetProperty("merlinops.status").GetString());
        Assert.False(message.GetProperty("metadata").GetProperty("merlinops.cloudWritesEnabled").GetBoolean());

        // The talk reads the traceId aloud to find the mission in Application Insights later.
        var traceId = System.Text.RegularExpressions.Regex.Match(text, @"traceId ([0-9a-f]{32})\b");
        Assert.True(traceId.Success, text);
        Assert.Equal(traceId.Groups[1].Value, message.GetProperty("metadata").GetProperty("merlinops.traceId").GetString());
    }

    [Fact]
    public async Task A2A_10_SendMessage_returns_a_wrapped_ROLE_AGENT_message()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var reply = await Post(client, Send10("msg-0001", Improve, id: "req-1"));

        Assert.Equal("req-1", reply.GetProperty("id").GetString());
        var message = reply.GetProperty("result").GetProperty("message");
        Assert.Equal("ROLE_AGENT", message.GetProperty("role").GetString());
        Assert.False(message.TryGetProperty("kind", out _));
        Assert.Contains("Decisión técnica: PASS", message.GetProperty("parts")[0].GetProperty("text").GetString());
    }

    [Theory]
    [InlineData("incident-policy-block", "Aprobación humana: NOT_REQUESTED")]
    [InlineData("INCIDENT-POLICY-BLOCK", "Decisión técnica: DENY")]
    [InlineData("Incident-Regression", "Estado: ROLLED_BACK_LOCAL")]
    [InlineData("incident-regression", "Estado: ROLLED_BACK_LOCAL")]
    public async Task An_allow_listed_scenario_identifier_selects_the_case(string scenario, string expected)
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var text = TextOf(await Post(client, Send03("msg-0001", $"Evalúa INC-2042 con el escenario {scenario}.")));
        Assert.Contains("escenario " + scenario.ToLowerInvariant(), text);
        Assert.Contains(expected, text);
    }

    [Theory]
    [InlineData("¿Qué tiempo hace hoy?")]
    [InlineData("Evalúa INC-2042 con incident-regression e incident-policy-block")]
    [InlineData("Evalúa INC-2042")]
    [InlineData("Evalúa INC-2042 con el escenario que bloquea la política")]
    [InlineData("Ahora evalúa la propuesta de los ocho reintentos de INC-2042")]
    [InlineData("Evalúa INC-2042 con el escenario incident-policy-blocked")]
    public async Task No_mission_starts_without_the_incident_or_without_exactly_one_scenario(string ask)
    {
        var evaluator = new CountingEvaluator();
        using var factory = new A2AFactory(evaluator);
        using var client = factory.CreateClient().As(Erika);
        var text = TextOf(await Post(client, Send03("msg-0001", ask)));
        Assert.Contains("No se ha iniciado ninguna misión", text);
        Assert.Equal(0, evaluator.Calls);
        // With the incident named, the refusal lists every identifier and what it means, never a default.
        if (ask.Contains("INC-2042"))
            Assert.Contains("incident-policy-block (la propuesta de ocho reintentos", text);
    }

    [Fact]
    public async Task Chat_history_and_message_text_are_never_echoed_or_stored()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var request = Send03("msg-0001", $"Evalúa INC-2042 con el escenario incident-improvement {Canary}", contextId: "ctx-123");
        request["params"]!["message"]!["metadata"] = JsonSerializer.SerializeToNode(new Dictionary<string, object>
        {
            ["copilotstudio.microsoft.com/a2a/chathistory"] = new[]
            {
                new { From = "user", Locale = "es-ES", Text = "mi contraseña es " + Canary, Timestamp = "2026-12-10T10:00:00Z" },
            },
        });
        var response = await client.PostAsync(Endpoint, Rpc(request));
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Canary, raw);

        var missionId = JsonDocument.Parse(raw).RootElement.GetProperty("result").GetProperty("metadata").GetProperty("merlinops.missionId").GetString();
        var view = await client.GetStringAsync($"/api/integrations/copilot/mission/{missionId}");
        Assert.DoesNotContain(Canary, view);
        Assert.Contains("\"provenance\":\"LOCAL_SYNTHETIC\"", view);
    }

    [Fact]
    public async Task A_retried_message_joins_the_same_mission()
    {
        var evaluator = new CountingEvaluator();
        using var factory = new A2AFactory(evaluator);
        using var client = factory.CreateClient().As(Erika);
        var first = MissionOf(await Post(client, Send03("msg-0001", Improve)));
        var retry = MissionOf(await Post(client, Send03("msg-0001", Improve)));
        Assert.Equal(first, retry);
        Assert.Equal(1, evaluator.Calls);

        var conflict = await Post(client, Send03("msg-0001", "Evalúa INC-2042 con el escenario incident-regression"));
        Assert.Equal(-32602, conflict.GetProperty("error").GetProperty("code").GetInt32());
    }

    [Fact]
    public async Task A_slow_mission_is_acknowledged_and_a_second_one_is_told_to_wait()
    {
        var gate = new GateEvaluator();
        using var factory = new A2AFactory(gate, waitSeconds: 1);
        using var client = factory.CreateClient().As(Erika);

        var first = await Post(client, Send03("msg-0001", Improve));
        Assert.Contains("Esto es un acuse, no un resultado ni una aprobación", TextOf(first));
        Assert.Contains(first.GetProperty("result").GetProperty("metadata").GetProperty("merlinops.status").GetString(),
            new[] { "PENDING_EVALUATION", "RUNNING" });

        var second = await Post(client, Send03("msg-0002", Improve));
        Assert.Contains("Hay otra misión de MerlinOps en curso", TextOf(second));
        Assert.False(second.GetProperty("result").GetProperty("metadata").TryGetProperty("merlinops.missionId", out _));

        gate.Release();
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(MissionOf(first));
        Assert.Contains("Decisión técnica: PASS", TextOf(await Post(client, Send03("msg-0001", Improve))));
    }

    [Theory]
    [InlineData("{", -32700)]
    [InlineData("[]", -32600)]
    [InlineData("""{"jsonrpc":"2.0","method":"message/send","params":{}}""", -32600)]
    [InlineData("""{"jsonrpc":"1.0","id":1,"method":"message/send","params":{}}""", -32600)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"message/stream","params":{}}""", -32601)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tasks/get","params":{}}""", -32601)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"message/send","params":{}}""", -32602)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"message/send","params":{"message":{"messageId":"x","parts":[]}}}""", -32602)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"message/send","params":{"message":{"messageId":"msg 0001 <b>","parts":[]}}}""", -32602)]
    public async Task Malformed_requests_get_json_rpc_errors(string body, int code)
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var response = await client.PostAsync(Endpoint, new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reply = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(code, reply.GetProperty("error").GetProperty("code").GetInt32());
        Assert.False(reply.TryGetProperty("result", out _));
    }

    [Fact]
    public async Task Oversized_bodies_are_rejected_before_parsing()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var response = await client.PostAsync(Endpoint, new StringContent(new string(' ', CopilotA2A.MaxBodyBytes + 1), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task An_unsafe_context_id_is_dropped_not_reflected()
    {
        using var factory = new A2AFactory();
        using var client = factory.CreateClient().As(Erika);
        var reply = await Post(client, Send03("msg-0001", Improve, contextId: "<script>x</script>"));
        Assert.False(reply.GetProperty("result").TryGetProperty("contextId", out _));
    }

    private static System.Text.Json.Nodes.JsonObject Send03(string messageId, string text, object? id = null, string? contextId = null)
    {
        var message = new System.Text.Json.Nodes.JsonObject
        {
            ["kind"] = "message", ["role"] = "user", ["messageId"] = messageId,
            ["parts"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject { ["kind"] = "text", ["text"] = text }),
        };
        if (contextId is not null) message["contextId"] = contextId;
        return new System.Text.Json.Nodes.JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = JsonSerializer.SerializeToNode(id ?? 1), ["method"] = "message/send",
            ["params"] = new System.Text.Json.Nodes.JsonObject { ["message"] = message },
        };
    }

    private static System.Text.Json.Nodes.JsonObject Send10(string messageId, string text, object id) => new()
    {
        ["jsonrpc"] = "2.0", ["id"] = JsonSerializer.SerializeToNode(id), ["method"] = "SendMessage",
        ["params"] = new System.Text.Json.Nodes.JsonObject
        {
            ["message"] = new System.Text.Json.Nodes.JsonObject
            {
                ["role"] = "ROLE_USER", ["messageId"] = messageId,
                ["parts"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject { ["text"] = text }),
            },
        },
    };

    private static StringContent Rpc(System.Text.Json.Nodes.JsonNode body) =>
        new(body.ToJsonString(), Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Post(HttpClient client, System.Text.Json.Nodes.JsonNode body)
    {
        var response = await client.PostAsync(Endpoint, Rpc(body));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static string TextOf(JsonElement reply)
    {
        var result = reply.GetProperty("result");
        var message = result.TryGetProperty("message", out var wrapped) ? wrapped : result;
        return message.GetProperty("parts")[0].GetProperty("text").GetString()!;
    }

    private static string MissionOf(JsonElement reply) =>
        reply.GetProperty("result").GetProperty("metadata").GetProperty("merlinops.missionId").GetString()!;

    private sealed class A2AFactory(
        IIncidentEvaluator? evaluator = null, bool a2aEnabled = true, string baseUrl = BaseUrl, int waitSeconds = 20, string? publicSurface = null)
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
            builder.UseSetting("MerlinOps:CopilotDelegation:A2AEnabled", a2aEnabled ? "true" : "false");
            builder.UseSetting("MerlinOps:CopilotDelegation:A2APublicBaseUrl", baseUrl);
            builder.UseSetting("MerlinOps:CopilotDelegation:A2AResultWaitSeconds", waitSeconds.ToString());
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(o =>
                {
                    o.DefaultScheme = CopilotDelegationTests.TestAuth.SchemeName;
                    o.DefaultAuthenticateScheme = CopilotDelegationTests.TestAuth.SchemeName;
                    o.DefaultChallengeScheme = CopilotDelegationTests.TestAuth.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, CopilotDelegationTests.TestAuth>(CopilotDelegationTests.TestAuth.SchemeName, _ => { });
                if (evaluator is not null) services.AddSingleton(evaluator);
            });
        }
    }

    private static IncidentImprovementEngine Engine() =>
        new(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml")));

    private sealed class CountingEvaluator : IIncidentEvaluator
    {
        private int _calls;
        public int Calls => _calls;

        public Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            return Engine().CompareAsync(scenario, cancellationToken: cancellationToken);
        }
    }

    private sealed class GateEvaluator : IIncidentEvaluator
    {
        private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Release() => _open.TrySetResult();

        public async Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken)
        {
            await _open.Task.WaitAsync(cancellationToken);
            return await Engine().CompareAsync(scenario, cancellationToken: cancellationToken);
        }
    }
}
