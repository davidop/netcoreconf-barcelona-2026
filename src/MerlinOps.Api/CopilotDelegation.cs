using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;

namespace MerlinOps.Api;

/// <summary>
/// Copilot Studio → MerlinOps delegation core (docs/copilot-studio-integration-design.md).
/// Transport-agnostic: the REST fallback maps onto it now; the A2A skill will map onto the same command.
/// Evidence is LOCAL + SYNTHETIC; Foundry may only explain the decision (FoundryExplainer.cs). No cloud writes, no approval. Disabled unless configured.
/// </summary>
public sealed class CopilotDelegationOptions
{
    public const string Section = "MerlinOps:CopilotDelegation";

    /// <summary>Off by default so the public demo gains no new route.</summary>
    public bool Enabled { get; set; }

    /// <summary>Entra authority with the tenant, e.g. https://login.microsoftonline.com/{tenant}/v2.0. Never committed.</summary>
    public string? Authority { get; set; }

    /// <summary>Application ID URI or client ID the access token must be issued for. Never committed.</summary>
    public string? Audience { get; set; }

    public string RequiredScope { get; set; } = "incident.evaluate";

    /// <summary>Object IDs (oid) of the demo users allowed to delegate. Empty means nobody.</summary>
    public string[] AllowedUsers { get; set; } = [];

    public string OperatorRole { get; set; } = "MerlinOps.Operator";

    public int MaxConcurrentMissions { get; set; } = 1;

    public int MissionTimeoutSeconds { get; set; } = 60;

    /// <summary>A2A adapter (CopilotA2A.cs). Off by default; requires <see cref="Enabled"/>.</summary>
    public bool A2AEnabled { get; set; }

    /// <summary>Public HTTPS base URL the agent card advertises, e.g. the Container App FQDN. Never committed.</summary>
    public string? A2APublicBaseUrl { get; set; }

    /// <summary>How long an A2A reply waits for the mission result before it answers with the acknowledgement.</summary>
    public int A2AResultWaitSeconds { get; set; } = 20;
}

public sealed record DelegationRequest(string IncidentId, string CorrelationId, string Scenario);

/// <summary>Contract receipt: an acknowledgement, never a result or an approval.</summary>
public sealed record DelegationReceipt(string MissionId, bool Accepted, string Status, bool CloudWritesEnabled);

/// <summary>What the private console may show. No user prompts, access tokens or transcripts; the model text is advisory.</summary>
public sealed record MissionView(
    string MissionId, string TraceId, string Provenance, string Scenario, string Status,
    string? TechnicalDecision, string? DecisionReason, string? Outcome, string? HumanApproval,
    int? V1ToolCalls, int? V2ToolCalls, bool CloudWritesEnabled, DateTimeOffset AcceptedAt, DateTimeOffset? CompletedAt,
    string? ModelStatus, string? Model, bool? ModelFallbackUsed, string? ModelExplanation,
    int? ModelInputTokens, int? ModelOutputTokens, IReadOnlyList<string>? ModelAttempts);

public enum DelegationResultKind { Accepted, Replayed, Conflict, Busy }

public sealed record DelegationResult(DelegationResultKind Kind, DelegationReceipt? Receipt);

/// <summary>Seam over the MAF incident workflow so tests can hold a mission open.</summary>
public interface IIncidentEvaluator
{
    Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken);
}

public sealed class LocalIncidentEvaluator(IncidentImprovementEngine engine) : IIncidentEvaluator
{
    public Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken) =>
        engine.CompareAsync(scenario, cancellationToken: cancellationToken);
}

public static class DelegationContract
{
    /// <summary>
    /// Serializer for delegation responses: camelCase, and properties without a value are omitted rather than
    /// sent as null. Power Platform connectors validate a null against the declared type even with x-nullable.
    /// </summary>
    public static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public const string IncidentId = "INC-2042";
    public const string DefaultScenario = "incident-improvement";
    public const int MaxBodyBytes = 4096;
    private static readonly HashSet<string> AllowedFields = new(StringComparer.Ordinal) { "incidentId", "correlationId", "scenario" };

    /// <summary>Strict parse: additionalProperties=false, enums enforced, the case is chosen by identifier, never by chat text.</summary>
    public static bool TryParse(JsonElement body, out DelegationRequest? request, out string? error)
    {
        request = null;
        if (body.ValueKind != JsonValueKind.Object) { error = "BODY_NOT_OBJECT"; return false; }

        string? incidentId = null, correlationId = null, scenario = null;
        foreach (var property in body.EnumerateObject())
        {
            if (!AllowedFields.Contains(property.Name)) { error = "UNKNOWN_FIELD"; return false; }
            if (property.Value.ValueKind != JsonValueKind.String) { error = "FIELD_NOT_STRING"; return false; }
            var value = property.Value.GetString();
            switch (property.Name)
            {
                case "incidentId": incidentId = value; break;
                case "correlationId": correlationId = value; break;
                default: scenario = value; break;
            }
        }

        if (incidentId != IncidentId) { error = "UNKNOWN_INCIDENT"; return false; }
        if (correlationId is null || correlationId.Length is < 8 or > 80) { error = "INVALID_CORRELATION_ID"; return false; }
        scenario ??= DefaultScenario;
        if (!IncidentImprovementEngine.Cases.Contains(scenario, StringComparer.Ordinal)) { error = "UNKNOWN_SCENARIO"; return false; }

        request = new DelegationRequest(incidentId, correlationId, scenario);
        error = null;
        return true;
    }
}

public sealed class CopilotDelegationService : IDisposable
{
    private readonly IIncidentEvaluator _evaluator;
    private readonly CopilotDelegationOptions _options;
    private readonly SemaphoreSlim _slots;
    private readonly ConcurrentDictionary<string, Mission> _byId = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Mission> _byActorCorrelation = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public CopilotDelegationService(IIncidentEvaluator evaluator, Microsoft.Extensions.Options.IOptions<CopilotDelegationOptions> options)
    {
        _evaluator = evaluator;
        _options = options.Value;
        _slots = new SemaphoreSlim(Math.Max(1, _options.MaxConcurrentMissions));
    }

    public DelegationResult Submit(string actor, DelegationRequest request)
    {
        var key = actor + "\n" + request.CorrelationId;
        var payloadHash = Hash(request);
        lock (_gate)
        {
            // Idempotency before capacity: a retry of an accepted mission never counts as new work.
            if (_byActorCorrelation.TryGetValue(key, out var existing))
                return existing.PayloadHash == payloadHash
                    ? new DelegationResult(DelegationResultKind.Replayed, existing.Receipt)
                    : new DelegationResult(DelegationResultKind.Conflict, null);

            if (!_slots.Wait(0)) return new DelegationResult(DelegationResultKind.Busy, null);

            // Join the caller's W3C trace when there is one, so the mission view's traceId is the App Insights operation ID.
            var parent = Activity.Current?.Context ?? default;
            var mission = new Mission(
                MissionId: "msn-" + Guid.NewGuid().ToString("N"),
                TraceId: parent.TraceId != default ? parent.TraceId.ToHexString() : Guid.NewGuid().ToString("N"),
                Actor: actor, PayloadHash: payloadHash, Scenario: request.Scenario,
                AcceptedAt: DateTimeOffset.UtcNow);
            _byActorCorrelation[key] = mission;
            _byId[mission.MissionId] = mission;
            mission.Completion = RunAsync(mission, parent);
            return new DelegationResult(DelegationResultKind.Accepted, mission.Receipt);
        }
    }

    /// <summary>Owner or operator only; anyone else gets nothing, so mission IDs are not an oracle.</summary>
    public MissionView? Find(string missionId, string actor, bool isOperator) =>
        _byId.TryGetValue(missionId, out var mission) && (isOperator || mission.Actor == actor) ? mission.View() : null;

    public Task WhenCompleted(string missionId) =>
        _byId.TryGetValue(missionId, out var mission) ? mission.Completion ?? Task.CompletedTask : Task.CompletedTask;

    private async Task RunAsync(Mission mission, ActivityContext parent)
    {
        await Task.Yield();
        // Tags are allow-listed: no actor object ID, correlation ID, token, prompt or model text.
        using var activity = MerlinOpsTelemetry.Source.StartActivity("merlinops.mission.evaluate", ActivityKind.Internal, parent);
        activity?.SetTag("merlinops.mission.id", mission.MissionId);
        activity?.SetTag("merlinops.scenario", mission.Scenario);
        activity?.SetTag("merlinops.data_provenance", "LOCAL_SYNTHETIC");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(1, _options.MissionTimeoutSeconds)));
        try
        {
            mission.Status = "RUNNING";
            var report = await _evaluator.EvaluateAsync(mission.Scenario, timeout.Token);
            mission.Report = report;
            mission.Status = "COMPLETED";
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            mission.Status = "TIMED_OUT";
        }
        catch (Exception)
        {
            // Never echo exception text: it could carry paths or payload fragments.
            mission.Status = "FAILED";
        }
        finally
        {
            mission.CompletedAt = DateTimeOffset.UtcNow;
            Record(activity, mission);
            _slots.Release();
        }
    }

    private static void Record(Activity? activity, Mission mission)
    {
        var r = mission.Report;
        var decision = r?.TechnicalDecision ?? "NONE";
        if (activity is not null)
        {
            activity.SetTag("merlinops.mission.status", mission.Status);
            activity.SetTag("merlinops.decision", decision);
            activity.SetTag("merlinops.decision_reason", r?.DecisionReason);
            activity.SetTag("merlinops.outcome", r?.Outcome);
            activity.SetTag("merlinops.human_approval", r?.HumanApproval);
            activity.SetTag("merlinops.model.status", r?.Foundry.Status);
            activity.SetTag("merlinops.model.name", r?.Foundry.Model);
            activity.SetTag("merlinops.model.fallback_used", r?.Foundry.FallbackUsed);
            activity.SetTag("merlinops.cloud_writes_enabled", false);
            activity.SetStatus(mission.Status == "COMPLETED" ? ActivityStatusCode.Ok : ActivityStatusCode.Error, mission.Status);
        }
        MerlinOpsTelemetry.Missions.Add(1,
            new KeyValuePair<string, object?>("merlinops.scenario", mission.Scenario),
            new KeyValuePair<string, object?>("merlinops.mission.status", mission.Status),
            new KeyValuePair<string, object?>("merlinops.decision", decision));
    }

    private static string Hash(DelegationRequest request) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            request.IncidentId + "\n" + request.CorrelationId + "\n" + request.Scenario)));

    public void Dispose() => _slots.Dispose();

    private sealed record Mission(string MissionId, string TraceId, string Actor, string PayloadHash, string Scenario, DateTimeOffset AcceptedAt)
    {
        public volatile string Status = "PENDING_EVALUATION";
        public IncidentImprovementReport? Report;
        public DateTimeOffset? CompletedAt;
        public Task? Completion;

        public DelegationReceipt Receipt => new(MissionId, true, "PENDING_EVALUATION", false);

        public MissionView View()
        {
            var r = Report;
            return new MissionView(MissionId, TraceId, "LOCAL_SYNTHETIC", Scenario, Status,
                r?.TechnicalDecision, r?.DecisionReason, r?.Outcome, r?.HumanApproval,
                r?.V1.ToolCalls, r?.V2.ToolCalls, false, AcceptedAt, CompletedAt,
                r?.Foundry.Status, r?.Foundry.Model, r?.Foundry.FallbackUsed, r?.Foundry.Explanation,
                r?.Foundry.InputTokens, r?.Foundry.OutputTokens, r?.Foundry.Attempts);
        }
    }
}

public static class DelegationClaims
{
    private const string ObjectIdClaim = "http://schemas.microsoft.com/identity/claims/objectidentifier";
    private const string ScopeClaim = "http://schemas.microsoft.com/identity/claims/scope";

    public static string? Actor(ClaimsPrincipal user) => user.FindFirst("oid")?.Value ?? user.FindFirst(ObjectIdClaim)?.Value;

    public static bool HasScope(ClaimsPrincipal user, string scope) =>
        user.FindAll("scp").Concat(user.FindAll(ScopeClaim))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains(scope, StringComparer.Ordinal);

    public static bool HasRole(ClaimsPrincipal user, string role) =>
        user.FindAll("roles").Concat(user.FindAll(ClaimTypes.Role)).Any(c => c.Value == role);
}

/// <summary>Delegated scope + backend allow-list. A header, a chat message or a correlation ID is never authorization.</summary>
public sealed class DelegationCallerRequirement : IAuthorizationRequirement;

public sealed class DelegationCallerHandler(Microsoft.Extensions.Options.IOptions<CopilotDelegationOptions> options)
    : AuthorizationHandler<DelegationCallerRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DelegationCallerRequirement requirement)
    {
        var o = options.Value;
        var actor = DelegationClaims.Actor(context.User);
        if (actor is not null
            && DelegationClaims.HasScope(context.User, o.RequiredScope)
            && o.AllowedUsers.Contains(actor, StringComparer.OrdinalIgnoreCase))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
