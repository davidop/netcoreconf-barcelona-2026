using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MerlinOps.Api;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static MerlinOps.Tests.CopilotDelegationTests;

namespace MerlinOps.Tests;

/// <summary>
/// HTTP surface of the verified human review: Erika (scope only) submits, David (scope + operator role) lists
/// and reviews. A test authentication scheme stands in for validated Entra tokens. Nothing is deployed.
/// </summary>
public sealed class MissionReviewHttpTests
{
    private const string MissionRoute = "/api/integrations/copilot/mission";
    private const string PendingRoute = "/api/integrations/copilot/missions/pending-review";
    private const string Erika = "11111111-aaaa-4aaa-8aaa-000000000001";
    private const string David = "22222222-bbbb-4bbb-8bbb-000000000002";
    private const string Operator = "MerlinOps.Operator";

    [Theory]
    [InlineData("GET", PendingRoute)]
    [InlineData("POST", "/api/integrations/copilot/mission/any-id/review")]
    public async Task Anonymous_is_401_on_both_routes(string method, string path)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient();
        var response = await client.SendAsync(Request(method, path, """{"decision":"APPROVE","reviewId":"rv-0000001"}"""));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("incident.evaluate", "")]
    [InlineData("", Operator)]
    public async Task Missing_role_or_scope_is_403(string scopes, string roles)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(David, scopes, roles);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(PendingRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(Request("POST", ReviewRoute("any-id"), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""))).StatusCode);
    }

    [Theory]
    [InlineData("""{"decision":"approve","reviewId":"rv-0000001"}""", "INVALID_DECISION")]
    [InlineData("""{"decision":"Approve","reviewId":"rv-0000001"}""", "INVALID_DECISION")]
    [InlineData("""{"decision":"OK","reviewId":"rv-0000001"}""", "INVALID_DECISION")]
    [InlineData("""{"decision":"APPROVE"}""", "INVALID_REVIEW_ID")]
    [InlineData("""{"decision":"APPROVE","reviewId":"short"}""", "INVALID_REVIEW_ID")]
    [InlineData("""{"decision":"APPROVE","reviewId":"rv-0000001","extra":"x"}""", "UNKNOWN_FIELD")]
    [InlineData("""{"decision":"APPROVE","reviewId":7}""", "FIELD_NOT_STRING")]
    [InlineData("[]", "BODY_NOT_OBJECT")]
    [InlineData("{not json", "INVALID_JSON")]
    public async Task Body_is_strict(string json, string error)
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(David, "incident.evaluate", Operator);
        var response = await client.SendAsync(Request("POST", ReviewRoute("any-id"), json));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(error, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Oversized_review_body_is_rejected()
    {
        using var factory = new DelegationFactory();
        using var client = factory.CreateClient().As(David, "incident.evaluate", Operator);
        var json = $$"""{"decision":"APPROVE","reviewId":"{{new string('x', DelegationContract.MaxBodyBytes)}}"}""";
        var response = await client.SendAsync(Request("POST", ReviewRoute("any-id"), json));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("BODY_TOO_LARGE", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Erika_submits_David_lists_and_approves_end_to_end()
    {
        using var factory = new DelegationFactory();
        var id = await SubmitAndComplete(factory, Erika);
        using var david = factory.CreateClient().As(David, "incident.evaluate", Operator);

        var pending = await david.GetFromJsonAsync<JsonElement>(PendingRoute);
        var listed = Assert.Single(pending.GetProperty("missions").EnumerateArray());
        Assert.Equal(id, listed.GetProperty("missionId").GetString());
        Assert.False(listed.GetProperty("selfSubmitted").GetBoolean());

        var review = await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""));
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        var body = await review.Content.ReadAsStringAsync();
        var view = JsonDocument.Parse(body).RootElement;
        Assert.Equal("APPROVED_NO_DEPLOYMENT", view.GetProperty("outcome").GetString());
        Assert.Equal("APPROVED", view.GetProperty("humanApproval").GetString());
        Assert.False(view.GetProperty("cloudWritesEnabled").GetBoolean());
        Assert.DoesNotContain(David, body);
        Assert.DoesNotContain("rv-0000001", body);

        Assert.Empty((await david.GetFromJsonAsync<JsonElement>(PendingRoute)).GetProperty("missions").EnumerateArray());
        using var erika = factory.CreateClient().As(Erika);
        var mine = await erika.GetFromJsonAsync<JsonElement>($"{MissionRoute}/{id}");
        Assert.Equal("APPROVED", mine.GetProperty("humanApproval").GetString());
    }

    [Fact]
    public async Task Self_review_is_403_with_SELF_REVIEW_FORBIDDEN()
    {
        using var factory = new DelegationFactory();
        var id = await SubmitAndComplete(factory, David, roles: Operator);
        using var david = factory.CreateClient().As(David, "incident.evaluate", Operator);

        var response = await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("SELF_REVIEW_FORBIDDEN", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Deny_mission_review_is_409_NOT_AWAITING_REVIEW()
    {
        using var factory = new DelegationFactory();
        var id = await SubmitAndComplete(factory, Erika, "incident-policy-block");
        using var david = factory.CreateClient().As(David, "incident.evaluate", Operator);

        var response = await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("NOT_AWAITING_REVIEW", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Unknown_mission_review_is_404()
    {
        using var factory = new DelegationFactory();
        using var david = factory.CreateClient().As(David, "incident.evaluate", Operator);
        var response = await david.SendAsync(Request("POST", ReviewRoute("msn-does-not-exist"), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Second_different_review_is_409_ALREADY_REVIEWED_and_same_review_is_200()
    {
        using var factory = new DelegationFactory();
        var id = await SubmitAndComplete(factory, Erika);
        using var david = factory.CreateClient().As(David, "incident.evaluate", Operator);

        Assert.Equal(HttpStatusCode.OK,
            (await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""))).StatusCode);

        var other = await david.SendAsync(Request("POST", ReviewRoute(id), """{"decision":"REJECT","reviewId":"rv-0000002"}"""));
        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.Equal("ALREADY_REVIEWED", (await other.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Delegation_only_surface_serves_both_routes()
    {
        using var factory = new DelegationFactory(publicSurface: "DelegationOnly");
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(PendingRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.SendAsync(Request("POST", ReviewRoute("any-id"), """{"decision":"APPROVE","reviewId":"rv-0000001"}"""))).StatusCode);
    }

    private static string ReviewRoute(string missionId) => $"{MissionRoute}/{missionId}/review";

    private static HttpRequestMessage Request(string method, string path, string json) => new(new HttpMethod(method), path)
    {
        Content = method == "POST" ? new StringContent(json, Encoding.UTF8, "application/json") : null,
    };

    private static async Task<string> SubmitAndComplete(DelegationFactory factory, string submitter,
        string scenario = "incident-improvement", string roles = "")
    {
        using var client = factory.CreateClient().As(submitter, "incident.evaluate", roles);
        var response = await client.PostAsJsonAsync(MissionRoute, new { incidentId = "INC-2042", correlationId = "corr-0001", scenario });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("missionId").GetString()!;
        await factory.Services.GetRequiredService<CopilotDelegationService>().WhenCompleted(id);
        return id;
    }
}
