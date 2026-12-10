using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using MerlinOps.Api;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Keeps the Power Platform custom connector (copilot-studio/connector) in sync with the API contract
/// and free of real identifiers. Offline: files only.
/// </summary>
public sealed class ConnectorDefinitionTests
{
    private static readonly string ConnectorDir = FindConnectorDirectory();
    private static readonly Regex Guid = new("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

    private static string FindConnectorDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "copilot-studio", "connector");
            if (Directory.Exists(candidate)) return candidate;
        }
        throw new DirectoryNotFoundException("copilot-studio/connector not found above the test output directory.");
    }

    private static JsonElement Load(string file) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(ConnectorDir, file))).RootElement;

    private static string[] Properties(JsonElement definition) =>
        definition.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order().ToArray();

    private static string[] CamelCaseRecordProperties<T>() =>
        typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name)).Order().ToArray();

    [Fact]
    public void Swagger_2_0_with_placeholder_https_host_and_entra_oauth()
    {
        var swagger = Load("apiDefinition.swagger.json");
        Assert.Equal("2.0", swagger.GetProperty("swagger").GetString());
        Assert.EndsWith(".invalid", swagger.GetProperty("host").GetString());
        Assert.Equal(["https"], swagger.GetProperty("schemes").EnumerateArray().Select(s => s.GetString()!).ToArray());
        var oauth = swagger.GetProperty("securityDefinitions").GetProperty("oauth2-auth");
        Assert.Equal("oauth2", oauth.GetProperty("type").GetString());
        Assert.Equal("accessCode", oauth.GetProperty("flow").GetString());
    }

    [Fact]
    public void Operations_match_the_delegation_routes_and_status_codes()
    {
        var paths = Load("apiDefinition.swagger.json").GetProperty("paths");
        var post = paths.GetProperty("/api/integrations/copilot/mission").GetProperty("post");
        var get = paths.GetProperty("/api/integrations/copilot/mission/{missionId}").GetProperty("get");

        Assert.Equal("SubmitMission", post.GetProperty("operationId").GetString());
        Assert.Equal("GetMission", get.GetProperty("operationId").GetString());
        Assert.Equal(["202", "400", "401", "403", "409", "429"], post.GetProperty("responses").EnumerateObject().Select(r => r.Name).ToArray());
        Assert.Equal(["200", "401", "403", "404"], get.GetProperty("responses").EnumerateObject().Select(r => r.Name).ToArray());

        var list = paths.GetProperty("/api/integrations/copilot/missions/pending-review").GetProperty("get");
        var review = paths.GetProperty("/api/integrations/copilot/mission/{missionId}/review").GetProperty("post");
        Assert.Equal("ListPendingReviews", list.GetProperty("operationId").GetString());
        Assert.Equal("ReviewMission", review.GetProperty("operationId").GetString());
        Assert.Equal(["200", "401", "403"], list.GetProperty("responses").EnumerateObject().Select(r => r.Name).ToArray());
        Assert.Equal(["200", "400", "401", "403", "404", "409"], review.GetProperty("responses").EnumerateObject().Select(r => r.Name).ToArray());
        foreach (var op in new[] { list, review })
            Assert.Contains("deploys nothing", op.GetProperty("description").GetString()!);
    }

    [Fact]
    public void Review_request_schema_mirrors_the_strict_contract()
    {
        var request = Load("apiDefinition.swagger.json").GetProperty("definitions").GetProperty("ReviewRequest");
        var props = request.GetProperty("properties");

        Assert.Equal(["decision", "reviewId"], Properties(request));
        Assert.Equal(["decision", "reviewId"], request.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order().ToArray());
        Assert.False(request.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal(["APPROVE", "REJECT"], props.GetProperty("decision").GetProperty("enum").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Equal(8, props.GetProperty("reviewId").GetProperty("minLength").GetInt32());
        Assert.Equal(80, props.GetProperty("reviewId").GetProperty("maxLength").GetInt32());
    }

    [Fact]
    public void Review_error_responses_carry_the_error_code_body_schema()
    {
        var swagger = Load("apiDefinition.swagger.json");
        var responses = swagger.GetProperty("paths").GetProperty("/api/integrations/copilot/mission/{missionId}/review")
            .GetProperty("post").GetProperty("responses");
        foreach (var status in new[] { "400", "403", "409" })
            Assert.Equal("#/definitions/ErrorResponse", responses.GetProperty(status).GetProperty("schema").GetProperty("$ref").GetString());

        var error = swagger.GetProperty("definitions").GetProperty("ErrorResponse");
        Assert.Equal("object", error.GetProperty("type").GetString());
        Assert.Equal(["error"], Properties(error));
        Assert.Equal("string", error.GetProperty("properties").GetProperty("error").GetProperty("type").GetString());
    }

    [Fact]
    public void Connector_0_4_1_is_derived_from_contract_0_4_0()
    {
        // 0.4.1 changes connector descriptions only; routes and schemas still mirror contract 0.4.0.
        var info = Load("apiDefinition.swagger.json").GetProperty("info");
        Assert.Equal("0.4.1", info.GetProperty("version").GetString());
        Assert.Contains("copilot-delegation.openapi.yaml 0.4.0", info.GetProperty("description").GetString());
        var yaml = File.ReadAllText(Path.Combine(ConnectorDir, "..", "..", "contracts", "copilot-delegation.openapi.yaml"));
        Assert.Matches(new Regex(@"^\s{2}version: 0\.4\.0\s*$", RegexOptions.Multiline), yaml);
    }

    [Fact]
    public void Connector_text_does_not_promise_a_platform_confirmation()
    {
        // The demo agent's harness has no confirm-before-run setting for connector tools; the confirmation
        // is asked by the agent's instructions. No description may tell readers to configure one.
        var text = File.ReadAllText(Path.Combine(ConnectorDir, "apiDefinition.swagger.json"));
        Assert.DoesNotContain("confirm before it runs", text, StringComparison.OrdinalIgnoreCase);
        var review = Load("apiDefinition.swagger.json").GetProperty("paths")
            .GetProperty("/api/integrations/copilot/mission/{missionId}/review").GetProperty("post");
        Assert.Contains("never infer a decision from a PASS", review.GetProperty("description").GetString());
    }

    [Fact]
    public void Request_schema_mirrors_the_strict_contract()
    {
        var request = Load("apiDefinition.swagger.json").GetProperty("definitions").GetProperty("DelegationRequest");
        var props = request.GetProperty("properties");

        Assert.Equal(["correlationId", "incidentId", "scenario"], Properties(request));
        Assert.Equal([DelegationContract.IncidentId], props.GetProperty("incidentId").GetProperty("enum").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Equal(IncidentImprovementEngine.Cases, props.GetProperty("scenario").GetProperty("enum").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Equal(DelegationContract.DefaultScenario, props.GetProperty("scenario").GetProperty("default").GetString());
        Assert.Equal(8, props.GetProperty("correlationId").GetProperty("minLength").GetInt32());
        Assert.Equal(80, props.GetProperty("correlationId").GetProperty("maxLength").GetInt32());
    }

    [Fact]
    public void Response_schemas_match_the_api_records()
    {
        var definitions = Load("apiDefinition.swagger.json").GetProperty("definitions");
        Assert.Equal(CamelCaseRecordProperties<DelegationReceipt>(), Properties(definitions.GetProperty("DelegationReceipt")));
        Assert.Equal(CamelCaseRecordProperties<MissionView>(), Properties(definitions.GetProperty("MissionView")));
        Assert.Equal(CamelCaseRecordProperties<PendingReviewView>(), Properties(definitions.GetProperty("PendingReviewView")));
        Assert.Equal(CamelCaseRecordProperties<PendingReviewList>(), Properties(definitions.GetProperty("PendingReviewList")));
    }

    [Fact]
    public void Connection_settings_use_entra_with_placeholders_only()
    {
        var oauth = Load("apiProperties.json").GetProperty("properties").GetProperty("connectionParameters")
            .GetProperty("token").GetProperty("oAuthSettings");
        Assert.Equal("aad", oauth.GetProperty("identityProvider").GetString());
        Assert.StartsWith("<", oauth.GetProperty("clientId").GetString());
        var custom = oauth.GetProperty("customParameters");
        Assert.Equal("api://<merlinops-api-app-id>", custom.GetProperty("ResourceUri").GetProperty("value").GetString());
        Assert.StartsWith("<", custom.GetProperty("TenantId").GetProperty("value").GetString());
    }

    [Fact]
    public void Connection_parameters_use_the_casing_power_platform_reads()
    {
        // Imported with camelCase keys, the tenant silently fell back to "common" (2026-12-09).
        var custom = Load("apiProperties.json").GetProperty("properties").GetProperty("connectionParameters")
            .GetProperty("token").GetProperty("oAuthSettings").GetProperty("customParameters");
        Assert.Equal(["EnableOnbehalfOfLogin", "LoginUri", "ResourceUri", "TenantId", "grantType"],
            custom.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray());
        // Managed identity with a federated credential on the client app: no client secret.
        Assert.Equal("authorization_code_with_federated_identity_credentials", custom.GetProperty("grantType").GetProperty("value").GetString());
    }

    [Fact]
    public void Title_fits_the_power_platform_limit()
    {
        // pac connector create rejects titles longer than 30 characters.
        var title = Load("apiDefinition.swagger.json").GetProperty("info").GetProperty("title").GetString()!;
        Assert.InRange(title.Length, 1, 30);
    }

    [Fact]
    public void Operations_use_summary_not_x_ms_summary()
    {
        // x-ms-summary applies to parameters and response schemas only; operations take their title from
        // summary. After the 0.4.0 update, Copilot Studio did not offer the two operations that had it.
        var paths = Load("apiDefinition.swagger.json").GetProperty("paths");
        foreach (var path in paths.EnumerateObject())
        foreach (var operation in path.Value.EnumerateObject())
        {
            var id = operation.Value.GetProperty("operationId").GetString();
            Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString()), id);
            Assert.False(operation.Value.TryGetProperty("x-ms-summary", out _), id);
        }
    }

    [Fact]
    public void Timestamps_are_plain_strings()
    {
        // The connector test validator rejects .NET's seven-digit fractions as date-time.
        var view = Load("apiDefinition.swagger.json").GetProperty("definitions").GetProperty("MissionView").GetProperty("properties");
        var pending = Load("apiDefinition.swagger.json").GetProperty("definitions").GetProperty("PendingReviewView").GetProperty("properties");
        foreach (var (props, names) in new[]
        {
            (view, new[] { "acceptedAt", "completedAt", "reviewedAt", "reviewExpiresAt" }),
            (pending, new[] { "acceptedAt", "reviewExpiresAt" }),
        })
        foreach (var name in names)
        {
            Assert.Equal("string", props.GetProperty(name).GetProperty("type").GetString());
            Assert.False(props.GetProperty(name).TryGetProperty("format", out _), name);
        }
    }

    [Theory]
    [InlineData("apiDefinition.swagger.json")]
    [InlineData("apiProperties.json")]
    public void No_real_identifiers_hosts_or_secrets_are_committed(string file)
    {
        var text = File.ReadAllText(Path.Combine(ConnectorDir, file));
        Assert.DoesNotMatch(Guid, text);
        Assert.DoesNotContain("azurecontainerapps.io", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("clientSecret", text, StringComparison.OrdinalIgnoreCase);
    }
}
