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
/// Evidence is LOCAL + SYNTHETIC; Foundry may only explain the decision (FoundryExplainer.cs). No cloud writes; an approval is counted only after server-side verification and deploys nothing. Disabled unless configured.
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

    /// <summary>
    /// Entra app role that may list and review missions. The value is echoed as <c>reviewerRole</c>; the 0.4.0 contract
    /// documents <c>MerlinOps.Operator</c>, so changing it requires a contract change.
    /// </summary>
    public string OperatorRole { get; set; } = "MerlinOps.Operator";

    public int MaxConcurrentMissions { get; set; } = 1;

    public int MissionTimeoutSeconds { get; set; } = 60;

    /// <summary>How long a PASS mission waits for a verified human review before it expires.</summary>
    public int ReviewWindowMinutes { get; set; } = 30;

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
    int? ModelInputTokens, int? ModelOutputTokens, IReadOnlyList<string>? ModelAttempts,
    string? ReviewerRole, DateTimeOffset? ReviewedAt, DateTimeOffset? ReviewExpiresAt);

/// <summary>A mission awaiting review. Never the submitter's object ID or name: only whether the caller submitted it.</summary>
public sealed record PendingReviewView(
    string MissionId, string Scenario, string TechnicalDecision, string? DecisionReason,
    DateTimeOffset AcceptedAt, DateTimeOffset ReviewExpiresAt, bool SelfSubmitted);

public sealed record PendingReviewList(IReadOnlyList<PendingReviewView> Missions);

public enum ReviewResultKind { Reviewed, Replayed, NotFound, SelfReview, NotAwaiting, Expired, AlreadyReviewed }

/// <summary>Result of a review attempt. The view is present only for Reviewed and Replayed.</summary>
public sealed record ReviewResult(ReviewResultKind Kind, MissionView? View);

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

public static class ReviewContract
{
    private static readonly HashSet<string> AllowedFields = new(StringComparer.Ordinal) { "decision", "reviewId" };

    /// <summary>
    /// Strict parse of a review body: no extra fields, the decision is exactly APPROVE or REJECT (never inferred
    /// from chat text), and the reviewId is a caller-chosen idempotency key of 8-80 characters.
    /// </summary>
    public static bool TryParse(JsonElement body, out (ReviewDecision Decision, string ReviewId) review, out string? error)
    {
        review = default;
        if (body.ValueKind != JsonValueKind.Object) { error = "BODY_NOT_OBJECT"; return false; }

        string? decision = null, reviewId = null;
        foreach (var property in body.EnumerateObject())
        {
            if (!AllowedFields.Contains(property.Name)) { error = "UNKNOWN_FIELD"; return false; }
            if (property.Value.ValueKind != JsonValueKind.String) { error = "FIELD_NOT_STRING"; return false; }
            if (property.Name == "decision") decision = property.Value.GetString();
            else reviewId = property.Value.GetString();
        }

        ReviewDecision parsed;
        switch (decision)
        {
            case "APPROVE": parsed = ReviewDecision.Approve; break;
            case "REJECT": parsed = ReviewDecision.Reject; break;
            default: error = "INVALID_DECISION"; return false;
        }
        if (reviewId is null || reviewId.Length is < 8 or > 80) { error = "INVALID_REVIEW_ID"; return false; }

        review = (parsed, reviewId);
        error = null;
        return true;
    }
}

public sealed class CopilotDelegationService : IDisposable
{
    // Review states (humanApproval) and the outcomes a review can record. A review never deploys anything.
    private const string NotRequested = "NOT_REQUESTED", Requested = "REQUESTED", Approved = "APPROVED",
        Rejected = "REJECTED", Expired = "EXPIRED";
    private const string AwaitingReview = "AWAITING_HUMAN_REVIEW", ApprovedNoDeployment = "APPROVED_NO_DEPLOYMENT",
        ReviewExpired = "REVIEW_EXPIRED";
    private const int MaxPendingListed = 10;

    private readonly IIncidentEvaluator _evaluator;
    private readonly CopilotDelegationOptions _options;
    private readonly IMissionReviewWorkflow _reviews;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _slots;
    private readonly ConcurrentDictionary<string, Mission> _byId = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Mission> _byActorCorrelation = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private long _sequence;

    public CopilotDelegationService(IIncidentEvaluator evaluator, Microsoft.Extensions.Options.IOptions<CopilotDelegationOptions> options,
        IMissionReviewWorkflow? reviews = null, TimeProvider? time = null)
    {
        _evaluator = evaluator;
        _options = options.Value;
        _reviews = reviews ?? new MafMissionReviewWorkflow();
        _time = time ?? TimeProvider.System;
        _slots = new SemaphoreSlim(Math.Max(1, _options.MaxConcurrentMissions));
    }

    /// <summary>Server-side budget for sending a verified decision to the review port.</summary>
    private static readonly TimeSpan CompleteBudget = TimeSpan.FromSeconds(15);

    private TimeSpan ReviewWindow => TimeSpan.FromMinutes(Math.Max(1, _options.ReviewWindowMinutes));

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
                missionId: "msn-" + Guid.NewGuid().ToString("N"),
                traceId: parent.TraceId != default ? parent.TraceId.ToHexString() : Guid.NewGuid().ToString("N"),
                actor: actor, payloadHash: payloadHash, scenario: request.Scenario,
                acceptedAt: _time.GetUtcNow(), sequence: ++_sequence);
            _byActorCorrelation[key] = mission;
            _byId[mission.MissionId] = mission;
            mission.Completion = RunAsync(mission, parent);
            return new DelegationResult(DelegationResultKind.Accepted, mission.Receipt);
        }
    }

    /// <summary>Owner or operator only; anyone else gets nothing, so mission IDs are not an oracle.</summary>
    public MissionView? Find(string missionId, string actor, bool isOperator)
    {
        if (!_byId.TryGetValue(missionId, out var mission) || !(isOperator || mission.Actor == actor)) return null;
        mission.ReviewLock.Wait();
        try
        {
            ExpireIfDue(mission);
            return mission.View();
        }
        finally { mission.ReviewLock.Release(); }
    }

    /// <summary>
    /// Missions awaiting a review whose window is still open, newest first, at most 10. Carries no identity:
    /// only whether the caller submitted the mission, so a reviewer can tell it cannot be approved by them.
    /// </summary>
    public PendingReviewList ListPendingReviews(string caller)
    {
        var awaiting = new List<(Mission Mission, PendingReviewView View)>();
        foreach (var mission in _byId.Values)
        {
            mission.ReviewLock.Wait();
            try
            {
                ExpireIfDue(mission);
                if (mission.HumanApproval != Requested || mission.Report is not { } r || mission.ReviewExpiresAt is not { } expiresAt)
                    continue;
                awaiting.Add((mission, new PendingReviewView(mission.MissionId, mission.Scenario, r.TechnicalDecision,
                    r.DecisionReason, mission.AcceptedAt, expiresAt, IsSubmitter(caller, mission))));
            }
            finally { mission.ReviewLock.Release(); }
        }
        return new PendingReviewList(awaiting
            .OrderByDescending(a => a.Mission.AcceptedAt).ThenByDescending(a => a.Mission.Sequence)
            .Take(MaxPendingListed).Select(a => a.View).ToList());
    }

    /// <summary>
    /// Records a verified review. The caller has already authenticated the reviewer and checked the operator
    /// role; this method enforces the rest, in this order (the order is the contract): unknown mission,
    /// four-eyes, idempotent replay, window, awaiting review. Only then is the decision sent to the review port.
    /// An approval is recorded as APPROVED_NO_DEPLOYMENT and deploys nothing.
    /// </summary>
    public async Task<ReviewResult> ReviewAsync(string missionId, string reviewer, ReviewDecision decision, string reviewId,
        CancellationToken cancellationToken)
    {
        // The span is a child of the caller's Activity.Current. Tags are allow-listed: never the reviewer's or
        // submitter's object ID, the review ID, the correlation ID or a token.
        using var activity = MerlinOpsTelemetry.Source.StartActivity("merlinops.mission.review", ActivityKind.Internal);
        var decisionTag = decision == ReviewDecision.Approve ? "APPROVE" : "REJECT";
        activity?.SetTag("merlinops.review.decision", decisionTag);
        activity?.SetTag("merlinops.cloud_writes_enabled", false);
        try
        {
            var result = await ReviewCoreAsync(missionId, reviewer, decision, reviewId, cancellationToken);
            var kind = ReviewResultTag(result.Kind);
            if (activity is not null)
            {
                // An unknown ID is caller input, so it is not echoed; outcome and approval need a mission view.
                if (result.Kind != ReviewResultKind.NotFound) activity.SetTag("merlinops.mission.id", missionId);
                activity.SetTag("merlinops.review.result", kind);
                if (result.View is { } view)
                {
                    activity.SetTag("merlinops.outcome", view.Outcome);
                    activity.SetTag("merlinops.human_approval", view.HumanApproval);
                }
                var ok = result.Kind is ReviewResultKind.Reviewed or ReviewResultKind.Replayed;
                activity.SetStatus(ok ? ActivityStatusCode.Ok : ActivityStatusCode.Error, ok ? null : kind);
            }
            RecordReview(decisionTag, kind);
            return result;
        }
        catch (Exception ex)
        {
            // Type name only: exception text could carry paths or payload fragments.
            if (activity is not null)
            {
                activity.SetTag("merlinops.mission.id", missionId);
                activity.SetTag("merlinops.review.result", "FAILED");
                activity.SetTag("error.type", ex.GetType().Name);
                activity.SetStatus(ActivityStatusCode.Error, "FAILED");
            }
            RecordReview(decisionTag, "FAILED");
            throw;
        }
    }

    private static void RecordReview(string decision, string result) =>
        MerlinOpsTelemetry.Reviews.Add(1,
            new KeyValuePair<string, object?>("merlinops.review.decision", decision),
            new KeyValuePair<string, object?>("merlinops.review.result", result));

    private static string ReviewResultTag(ReviewResultKind kind) => kind switch
    {
        ReviewResultKind.Reviewed => "REVIEWED",
        ReviewResultKind.Replayed => "REPLAYED",
        ReviewResultKind.NotFound => "NOT_FOUND",
        ReviewResultKind.SelfReview => "SELF_REVIEW",
        ReviewResultKind.NotAwaiting => "NOT_AWAITING",
        ReviewResultKind.Expired => "EXPIRED",
        ReviewResultKind.AlreadyReviewed => "ALREADY_REVIEWED",
        _ => "UNKNOWN",
    };

    private async Task<ReviewResult> ReviewCoreAsync(string missionId, string reviewer, ReviewDecision decision, string reviewId,
        CancellationToken cancellationToken)
    {
        if (!_byId.TryGetValue(missionId, out var mission)) return new ReviewResult(ReviewResultKind.NotFound, null);

        await mission.ReviewLock.WaitAsync(cancellationToken);
        try
        {
            if (IsSubmitter(reviewer, mission)) return new ReviewResult(ReviewResultKind.SelfReview, null);

            if (mission.HumanApproval is Approved or Rejected)
                return mission.ReviewId == reviewId && mission.Decision == decision
                    ? new ReviewResult(ReviewResultKind.Replayed, mission.View())
                    : new ReviewResult(ReviewResultKind.AlreadyReviewed, null);

            ExpireIfDue(mission);
            if (mission.HumanApproval == Expired) return new ReviewResult(ReviewResultKind.Expired, null);
            if (mission.HumanApproval != Requested) return new ReviewResult(ReviewResultKind.NotAwaiting, null);

            // Past this point the verified decision goes to the port. A server-side budget, NOT linked to the
            // caller's token, bounds it: a client disconnect must not consume the verified review.
            string outcome;
            try
            {
                var pending = mission.Pending ?? throw new InvalidOperationException("The pending review is not available.");
                using var budget = new CancellationTokenSource(CompleteBudget);
                outcome = await pending.CompleteAsync(new ReviewPortResponse(decision, _options.OperatorRole), budget.Token);
                var expected = decision == ReviewDecision.Approve ? ApprovedNoDeployment : Rejected;
                if (outcome != expected)
                    throw new InvalidOperationException("The review workflow recorded an unexpected outcome.");
            }
            catch
            {
                // Fail closed exactly like a start failure: CompleteAsync is one-shot, so the review can no longer
                // be recorded. Never APPROVED/REJECTED on failure; the caller maps the exception to a bare 500.
                mission.HumanApproval = NotRequested;
                mission.ReviewExpiresAt = null;
                await ReleasePendingAsync(mission);
                throw;
            }

            mission.Outcome = outcome;
            mission.HumanApproval = decision == ReviewDecision.Approve ? Approved : Rejected;
            mission.ReviewedAt = _time.GetUtcNow();
            mission.ReviewerRole = _options.OperatorRole;
            mission.Decision = decision;
            mission.ReviewId = reviewId;
            await ReleasePendingAsync(mission);
            return new ReviewResult(ReviewResultKind.Reviewed, mission.View());
        }
        finally { mission.ReviewLock.Release(); }
    }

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

            // Only a PASS whose outcome is still AWAITING_HUMAN_REVIEW reaches the review port: DENY, rollback
            // and recovery outcomes never do. Checked on the outcome, not on the technical decision.
            IPendingReview? pending = null;
            if (report.Outcome == AwaitingReview)
            {
                try { pending = await _reviews.StartAsync(mission.MissionId, mission.Scenario, timeout.Token); }
                catch (Exception startFailure)
                {
                    // Fail closed: the review stays NOT_REQUESTED. Leave a diagnosable signal: the type name only, never the message.
                    pending = null;
                    activity?.SetTag("merlinops.review.start", "FAILED");
                    activity?.SetTag("error.type", startFailure.GetType().Name);
                }
            }

            await mission.ReviewLock.WaitAsync(CancellationToken.None);
            try
            {
                mission.Report = report;
                mission.Outcome = report.Outcome;
                // The evaluator never grants approval: only a review recorded by this service can.
                mission.HumanApproval = NotRequested;
                if (pending is not null)
                {
                    mission.Pending = pending;
                    mission.HumanApproval = Requested;
                    mission.ReviewExpiresAt = _time.GetUtcNow() + ReviewWindow;
                }
                mission.Status = "COMPLETED";
            }
            finally { mission.ReviewLock.Release(); }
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
            mission.CompletedAt = _time.GetUtcNow();
            Record(activity, mission);
            _slots.Release();
        }
    }

    /// <summary>Lazy expiry; the caller holds the mission's ReviewLock. The window boundary itself is expired.</summary>
    private void ExpireIfDue(Mission mission)
    {
        if (mission.HumanApproval != Requested || mission.ReviewExpiresAt is not { } expiresAt || _time.GetUtcNow() < expiresAt)
            return;
        mission.HumanApproval = Expired;
        mission.Outcome = ReviewExpired;
        var release = ReleasePendingAsync(mission);
        if (!release.IsCompletedSuccessfully) release.AsTask().GetAwaiter().GetResult();
    }

    /// <summary>Takes the pending review exactly once (atomic swap) and disposes it; later calls find nothing.</summary>
    private static async ValueTask ReleasePendingAsync(Mission mission)
    {
        var pending = Interlocked.Exchange(ref mission.Pending, null);
        if (pending is null) return;
        try { await pending.DisposeAsync(); }
        catch (Exception) { /* The review state is already settled; a failed release must not change it. */ }
    }

    private static bool IsSubmitter(string caller, Mission mission) =>
        string.Equals(caller, mission.Actor, StringComparison.OrdinalIgnoreCase);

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
            // The mission's own value (REQUESTED for a PASS awaiting review), not the report's, which never grants approval.
            activity.SetTag("merlinops.human_approval", mission.HumanApproval);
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

    public void Dispose()
    {
        foreach (var mission in _byId.Values)
        {
            var pending = Interlocked.Exchange(ref mission.Pending, null);
            if (pending is null) continue;
            var release = pending.DisposeAsync();
            if (!release.IsCompletedSuccessfully) release.AsTask().GetAwaiter().GetResult();
        }
        _slots.Dispose();
    }

    // A class, not a record: a record's synthesized ToString would print Actor (object ID) and ReviewId if ever logged.
    private sealed class Mission(string missionId, string traceId, string actor, string payloadHash, string scenario,
        DateTimeOffset acceptedAt, long sequence)
    {
        public string MissionId { get; } = missionId;
        public string TraceId { get; } = traceId;
        public string Actor { get; } = actor;
        public string PayloadHash { get; } = payloadHash;
        public string Scenario { get; } = scenario;
        public DateTimeOffset AcceptedAt { get; } = acceptedAt;
        public long Sequence { get; } = sequence;

        public volatile string Status = "PENDING_EVALUATION";
        public IncidentImprovementReport? Report;
        public DateTimeOffset? CompletedAt;
        public Task? Completion;

        // Review state: read and written only under ReviewLock. ReviewId is idempotency only, never in a view.
        public readonly SemaphoreSlim ReviewLock = new(1, 1);
        public string? Outcome;
        public string? HumanApproval;
        public DateTimeOffset? ReviewExpiresAt;
        public DateTimeOffset? ReviewedAt;
        public string? ReviewerRole;
        public ReviewDecision? Decision;
        public string? ReviewId;
        public IPendingReview? Pending;

        public DelegationReceipt Receipt => new(MissionId, true, "PENDING_EVALUATION", false);

        public MissionView View()
        {
            var r = Report;
            return new MissionView(MissionId, TraceId, "LOCAL_SYNTHETIC", Scenario, Status,
                r?.TechnicalDecision, r?.DecisionReason, Outcome, HumanApproval,
                r?.V1.ToolCalls, r?.V2.ToolCalls, false, AcceptedAt, CompletedAt,
                r?.Foundry.Status, r?.Foundry.Model, r?.Foundry.FallbackUsed, r?.Foundry.Explanation,
                r?.Foundry.InputTokens, r?.Foundry.OutputTokens, r?.Foundry.Attempts,
                ReviewerRole, ReviewedAt, ReviewExpiresAt);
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

/// <summary>
/// Reviewer: delegated scope + the operator role. No allow-list: the role is the grant. Whether the reviewer
/// submitted the mission is decided by the service (four-eyes), not here.
/// </summary>
public sealed class DelegationReviewerRequirement : IAuthorizationRequirement;

public sealed class DelegationReviewerHandler(Microsoft.Extensions.Options.IOptions<CopilotDelegationOptions> options)
    : AuthorizationHandler<DelegationReviewerRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DelegationReviewerRequirement requirement)
    {
        var o = options.Value;
        if (DelegationClaims.Actor(context.User) is not null
            && DelegationClaims.HasScope(context.User, o.RequiredScope)
            && DelegationClaims.HasRole(context.User, o.OperatorRole))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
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
