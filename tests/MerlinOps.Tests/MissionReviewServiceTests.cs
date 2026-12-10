using System.Text.Json;
using MerlinOps.Api;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// The delegation service, not a chat message, decides whether a review counts: four-eyes, PASS-only,
/// review window, idempotency and a pending list that carries no identity. No HTTP, no Entra, no cloud.
/// LOCAL + SYNTHETIC evidence; an approval deploys nothing.
/// </summary>
public sealed class MissionReviewServiceTests
{
    private const string Erika = "11111111-aaaa-4aaa-8aaa-000000000001";
    private const string David = "22222222-bbbb-4bbb-8bbb-000000000002";
    private const string Pass = "incident-improvement";
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(30);

    // ---- lifecycle -------------------------------------------------------------------------------

    [Fact]
    public async Task Pass_mission_requests_review_with_a_window()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var id = await SubmitAsync(service, Erika, Pass);

        var view = service.Find(id, Erika, isOperator: false)!;
        Assert.Equal("COMPLETED", view.Status);
        Assert.Equal("PASS", view.TechnicalDecision);
        Assert.Equal("AWAITING_HUMAN_REVIEW", view.Outcome);
        Assert.Equal("REQUESTED", view.HumanApproval);
        Assert.Equal(view.AcceptedAt + Window, view.ReviewExpiresAt);
        Assert.Equal(time.GetUtcNow() + Window, view.ReviewExpiresAt);
        Assert.Null(view.ReviewedAt);
        Assert.Null(view.ReviewerRole);
        Assert.False(view.CloudWritesEnabled);
    }

    [Fact]
    public async Task Approve_by_another_operator_records_APPROVED_NO_DEPLOYMENT()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var id = await SubmitAsync(service, Erika, Pass);
        time.Advance(TimeSpan.FromMinutes(5));

        var result = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);

        Assert.Equal(ReviewResultKind.Reviewed, result.Kind);
        var view = result.View!;
        Assert.Equal("COMPLETED", view.Status);
        Assert.Equal("APPROVED_NO_DEPLOYMENT", view.Outcome);
        Assert.Equal("APPROVED", view.HumanApproval);
        Assert.Equal("MerlinOps.Operator", view.ReviewerRole);
        Assert.Equal(time.GetUtcNow(), view.ReviewedAt);
        Assert.False(view.CloudWritesEnabled);
        Assert.Equal(JsonOf(view), JsonOf(service.Find(id, David, isOperator: true)));
    }

    [Fact]
    public async Task Reject_records_REJECTED()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var id = await SubmitAsync(service, Erika, Pass);

        var result = await service.ReviewAsync(id, David, ReviewDecision.Reject, "review-0001", default);

        Assert.Equal(ReviewResultKind.Reviewed, result.Kind);
        Assert.Equal("REJECTED", result.View!.Outcome);
        Assert.Equal("REJECTED", result.View.HumanApproval);
        Assert.Equal("MerlinOps.Operator", result.View.ReviewerRole);
        Assert.Equal(time.GetUtcNow(), result.View.ReviewedAt);
        Assert.False(result.View.CloudWritesEnabled);
    }

    [Fact]
    public async Task Unknown_mission_is_NotFound()
    {
        using var service = Service(new ManualTime());
        var result = await service.ReviewAsync("msn-does-not-exist", David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.NotFound, result.Kind);
        Assert.Null(result.View);
    }

    [Theory]
    [InlineData(Erika)]
    [InlineData("11111111-AAAA-4AAA-8AAA-000000000001")] // object IDs are GUIDs: the comparison ignores case
    public async Task Submitter_cannot_review_their_own_mission(string reviewer)
    {
        using var service = Service(new ManualTime());
        var id = await SubmitAsync(service, Erika, Pass);
        var before = JsonOf(service.Find(id, Erika, isOperator: false));

        var result = await service.ReviewAsync(id, reviewer, ReviewDecision.Approve, "review-0001", default);

        Assert.Equal(ReviewResultKind.SelfReview, result.Kind);
        Assert.Null(result.View);
        Assert.Equal(before, JsonOf(service.Find(id, Erika, isOperator: false)));
        Assert.Equal("REQUESTED", service.Find(id, Erika, isOperator: false)!.HumanApproval);
    }

    [Theory]
    [InlineData("incident-policy-block", "COMPLETED", "BLOCKED")]
    [InlineData("incident-regression", "COMPLETED", "ROLLED_BACK_LOCAL")] // a PASS that ends rolled back
    [InlineData("incident-missing-evidence", "COMPLETED", "BLOCKED")]
    [InlineData("evaluator-throws", "FAILED", null)]
    [InlineData("evaluator-times-out", "TIMED_OUT", null)]
    public async Task Deny_regression_missing_evidence_failed_and_timed_out_missions_are_NotAwaiting(
        string scenarioOrFault, string status, string? outcome)
    {
        var reviews = new CountingReviewWorkflow(new MafMissionReviewWorkflow());
        IIncidentEvaluator evaluator = scenarioOrFault switch
        {
            "evaluator-throws" => new ThrowingEvaluator(),
            "evaluator-times-out" => new CopilotDelegationTests.GateEvaluator(), // never released
            _ => Local(),
        };
        var scenario = scenarioOrFault.StartsWith("evaluator-", StringComparison.Ordinal) ? Pass : scenarioOrFault;
        using var service = Service(new ManualTime(), reviews, evaluator, timeoutSeconds: 1);
        var id = await SubmitAsync(service, Erika, scenario);

        var view = service.Find(id, David, isOperator: true)!;
        Assert.Equal(status, view.Status);
        Assert.Equal(outcome, view.Outcome);
        Assert.NotEqual("REQUESTED", view.HumanApproval);
        Assert.Null(view.ReviewExpiresAt);
        Assert.Equal(0, reviews.Started); // never reaches the review port
        Assert.Empty(service.ListPendingReviews(David).Missions);

        var result = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.NotAwaiting, result.Kind);
        Assert.Null(result.View);
        Assert.NotEqual("APPROVED", service.Find(id, David, isOperator: true)!.HumanApproval);
    }

    [Fact]
    public async Task Review_while_running_is_NotAwaiting_then_works_after_completion()
    {
        var gate = new CopilotDelegationTests.GateEvaluator();
        using var service = Service(new ManualTime(), evaluator: gate);
        var id = service.Submit(Erika, Request("corr-running-01", Pass)).Receipt!.MissionId;

        var early = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.NotAwaiting, early.Kind);
        Assert.Empty(service.ListPendingReviews(David).Missions);

        gate.Release();
        await service.WhenCompleted(id);
        var late = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.Reviewed, late.Kind);
        Assert.Equal("APPROVED", late.View!.HumanApproval);
    }

    // ---- window ----------------------------------------------------------------------------------

    [Fact]
    public async Task Expired_window_is_consistent_across_view_list_and_review()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var listedFirst = await SubmitAsync(service, Erika, Pass, "corr-expired-01");
        var reviewedFirst = await SubmitAsync(service, Erika, Pass, "corr-expired-02");

        time.Advance(Window - TimeSpan.FromSeconds(1));
        Assert.Equal(2, service.ListPendingReviews(David).Missions.Count);

        time.Advance(TimeSpan.FromSeconds(1)); // exactly the window: the boundary is expired

        // Path 1: list, then view, then review.
        Assert.Empty(service.ListPendingReviews(David).Missions);
        var view = service.Find(listedFirst, David, isOperator: true)!;
        Assert.Equal("EXPIRED", view.HumanApproval);
        Assert.Equal("REVIEW_EXPIRED", view.Outcome);
        Assert.Equal("COMPLETED", view.Status);
        Assert.Null(view.ReviewedAt);
        var review = await service.ReviewAsync(listedFirst, David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.Expired, review.Kind);
        Assert.Null(review.View);

        // Path 2: review first, then view.
        var first = await service.ReviewAsync(reviewedFirst, David, ReviewDecision.Approve, "review-0002", default);
        Assert.Equal(ReviewResultKind.Expired, first.Kind);
        var after = service.Find(reviewedFirst, Erika, isOperator: false)!;
        Assert.Equal("EXPIRED", after.HumanApproval);
        Assert.Equal("REVIEW_EXPIRED", after.Outcome);
    }

    [Fact]
    public async Task Expired_pending_review_is_disposed_exactly_once_and_never_completed()
    {
        var time = new ManualTime();
        var reviews = new FakeReviewWorkflow();
        using var service = Service(time, reviews);
        var id = await SubmitAsync(service, Erika, Pass);
        var pending = Assert.Single(reviews.Pendings);

        time.Advance(Window);
        service.Find(id, Erika, isOperator: false);
        service.ListPendingReviews(David);
        Assert.Equal(ReviewResultKind.Expired, (await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default)).Kind);
        service.Find(id, Erika, isOperator: false);

        Assert.Equal(1, pending.Disposed);
        Assert.Equal(0, pending.Completed);
    }

    // ---- idempotency -----------------------------------------------------------------------------

    [Fact]
    public async Task Same_reviewId_and_decision_replays_the_same_view()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var id = await SubmitAsync(service, Erika, Pass);
        var first = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);
        time.Advance(TimeSpan.FromMinutes(1));

        var again = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);

        Assert.Equal(ReviewResultKind.Reviewed, first.Kind);
        Assert.Equal(ReviewResultKind.Replayed, again.Kind);
        Assert.Equal(JsonOf(first.View), JsonOf(again.View));
    }

    [Fact]
    public async Task Same_reviewId_replays_even_after_the_window_closed()
    {
        var time = new ManualTime();
        using var service = Service(time);
        var id = await SubmitAsync(service, Erika, Pass);
        var first = await service.ReviewAsync(id, David, ReviewDecision.Reject, "review-0001", default);
        time.Advance(Window + TimeSpan.FromMinutes(1));

        var again = await service.ReviewAsync(id, David, ReviewDecision.Reject, "review-0001", default);

        Assert.Equal(ReviewResultKind.Replayed, again.Kind);
        Assert.Equal(JsonOf(first.View), JsonOf(again.View));
        Assert.Equal("REJECTED", service.Find(id, Erika, isOperator: false)!.HumanApproval);
    }

    [Fact]
    public async Task Different_decision_or_reviewId_after_review_is_AlreadyReviewed()
    {
        using var service = Service(new ManualTime());
        var id = await SubmitAsync(service, Erika, Pass);
        var first = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);

        var otherDecision = await service.ReviewAsync(id, David, ReviewDecision.Reject, "review-0001", default);
        var otherReviewId = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0002", default);

        Assert.Equal(ReviewResultKind.AlreadyReviewed, otherDecision.Kind);
        Assert.Equal(ReviewResultKind.AlreadyReviewed, otherReviewId.Kind);
        Assert.Null(otherDecision.View);
        Assert.Null(otherReviewId.View);
        Assert.Equal(JsonOf(first.View), JsonOf(service.Find(id, David, isOperator: true)));
    }

    [Fact]
    public async Task Concurrent_reviews_produce_exactly_one_decision()
    {
        using var service = Service(new ManualTime());
        var id = await SubmitAsync(service, Erika, Pass);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = Enumerable.Range(0, 10).Select(i => Task.Run(async () =>
        {
            await start.Task;
            var decision = i % 2 == 0 ? ReviewDecision.Approve : ReviewDecision.Reject;
            var reviewId = "review-000" + (i % 3);
            return (decision, reviewId, result: await service.ReviewAsync(id, David, decision, reviewId, default));
        })).ToArray();
        start.SetResult();
        var results = await Task.WhenAll(attempts);

        var winner = Assert.Single(results, r => r.result.Kind == ReviewResultKind.Reviewed);
        foreach (var (decision, reviewId, result) in results.Where(r => r.result.Kind != ReviewResultKind.Reviewed))
        {
            var sameRequest = decision == winner.decision && reviewId == winner.reviewId;
            Assert.Equal(sameRequest ? ReviewResultKind.Replayed : ReviewResultKind.AlreadyReviewed, result.Kind);
            if (sameRequest) Assert.Equal(JsonOf(winner.result.View), JsonOf(result.View));
        }
        Assert.Equal(JsonOf(winner.result.View), JsonOf(service.Find(id, David, isOperator: true)));
        Assert.Equal(winner.decision == ReviewDecision.Approve ? "APPROVED" : "REJECTED", winner.result.View!.HumanApproval);
    }

    // ---- fail closed -----------------------------------------------------------------------------

    [Fact]
    public async Task Review_workflow_start_failure_fails_closed()
    {
        using var service = Service(new ManualTime(), new ThrowingStartReviewWorkflow());
        var id = await SubmitAsync(service, Erika, Pass);

        var view = service.Find(id, David, isOperator: true)!;
        Assert.Equal("COMPLETED", view.Status);
        Assert.Equal("NOT_REQUESTED", view.HumanApproval);
        Assert.Null(view.ReviewExpiresAt);
        Assert.Empty(service.ListPendingReviews(David).Missions);
        Assert.Equal(ReviewResultKind.NotAwaiting,
            (await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default)).Kind);
    }

    [Fact]
    public async Task Review_completion_failure_fails_closed_and_never_approves()
    {
        var reviews = new FakeReviewWorkflow(completeThrows: true);
        using var service = Service(new ManualTime(), reviews);
        var id = await SubmitAsync(service, Erika, Pass);

        // The current call still fails (the route maps it to a bare 500).
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default));

        // Fail closed exactly like a start failure: no longer requested, not listed, never approved.
        var view = service.Find(id, David, isOperator: true)!;
        Assert.Equal("NOT_REQUESTED", view.HumanApproval);
        Assert.Equal("AWAITING_HUMAN_REVIEW", view.Outcome);
        Assert.Null(view.ReviewExpiresAt);
        Assert.Null(view.ReviewedAt);
        Assert.Null(view.ReviewerRole);
        Assert.Empty(service.ListPendingReviews(David).Missions);

        var again = await service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", default);
        Assert.Equal(ReviewResultKind.NotAwaiting, again.Kind);
        Assert.Null(again.View);
        var pending = reviews.Pendings.Single();
        Assert.Equal(1, pending.Completed);
        Assert.Equal(1, pending.Disposed);
    }

    [Fact]
    public async Task Caller_cancellation_during_completion_does_not_cancel_the_verified_review()
    {
        var reviews = new GatedReviewWorkflow();
        using var service = Service(new ManualTime(), reviews);
        var id = await SubmitAsync(service, Erika, Pass);
        var pending = Assert.Single(reviews.Pendings);

        using var caller = new CancellationTokenSource();
        var review = service.ReviewAsync(id, David, ReviewDecision.Approve, "review-0001", caller.Token);
        await pending.Entered.WaitAsync(TimeSpan.FromSeconds(10));
        caller.Cancel(); // the client disconnects while the decision is at the port
        pending.Release();
        var result = await review.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(pending.TokenWasCancelled);
        Assert.True(pending.TokenCanBeCancelled); // bounded by a server-side budget, not unbounded
        Assert.Equal(ReviewResultKind.Reviewed, result.Kind);
        Assert.Equal("APPROVED", result.View!.HumanApproval);
        Assert.Equal("APPROVED_NO_DEPLOYMENT", result.View.Outcome);
    }

    [Fact]
    public async Task Slot_is_released_while_waiting_for_review()
    {
        using var service = Service(new ManualTime(), maxConcurrent: 1);
        var first = await SubmitAsync(service, Erika, Pass, "corr-slot-0001");
        Assert.Equal("REQUESTED", service.Find(first, Erika, isOperator: false)!.HumanApproval);

        var second = service.Submit(Erika, Request("corr-slot-0002", Pass));
        Assert.Equal(DelegationResultKind.Accepted, second.Kind);
        await service.WhenCompleted(second.Receipt!.MissionId);
    }

    // ---- pending list ----------------------------------------------------------------------------

    [Fact]
    public async Task List_has_only_awaiting_unexpired_newest_first_max_10()
    {
        var time = new ManualTime();
        using var service = Service(time, maxConcurrent: 20);
        var expired = await SubmitAsync(service, Erika, Pass, "corr-list-expired");
        time.Advance(Window + TimeSpan.FromMinutes(1));

        var passes = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            time.Advance(TimeSpan.FromSeconds(1));
            passes.Add(await SubmitAsync(service, Erika, Pass, $"corr-list-pass-{i:00}"));
        }
        time.Advance(TimeSpan.FromSeconds(1));
        var denied = await SubmitAsync(service, Erika, "incident-policy-block", "corr-list-deny");
        time.Advance(TimeSpan.FromSeconds(1));
        var reviewed = await SubmitAsync(service, Erika, Pass, "corr-list-reviewed");
        Assert.Equal(ReviewResultKind.Reviewed,
            (await service.ReviewAsync(reviewed, David, ReviewDecision.Approve, "review-0001", default)).Kind);

        var list = service.ListPendingReviews(David).Missions;

        Assert.Equal(10, list.Count);
        Assert.Equal(passes.AsEnumerable().Reverse().Take(10), list.Select(m => m.MissionId));
        Assert.DoesNotContain(list, m => m.MissionId == expired || m.MissionId == denied || m.MissionId == reviewed);
        for (var i = 1; i < list.Count; i++) Assert.True(list[i - 1].AcceptedAt > list[i].AcceptedAt);
        Assert.All(list, m =>
        {
            Assert.Equal("PASS", m.TechnicalDecision);
            Assert.Equal(Pass, m.Scenario);
            Assert.Equal(m.AcceptedAt + Window, m.ReviewExpiresAt);
            Assert.False(m.SelfSubmitted);
        });
    }

    [Fact]
    public async Task List_marks_selfSubmitted_and_carries_no_identity()
    {
        var time = new ManualTime();
        using var service = Service(time, maxConcurrent: 4);
        var erikas = await SubmitAsync(service, Erika, Pass, "corr-self-erika");
        time.Advance(TimeSpan.FromSeconds(1));
        var davids = await SubmitAsync(service, David, Pass, "corr-self-david");

        var list = service.ListPendingReviews(David);
        Assert.Equal([davids, erikas], list.Missions.Select(m => m.MissionId));
        Assert.True(list.Missions[0].SelfSubmitted);
        Assert.False(list.Missions[1].SelfSubmitted);
        Assert.True(service.ListPendingReviews(David.ToUpperInvariant()).Missions[0].SelfSubmitted);

        var json = JsonSerializer.Serialize(list, DelegationContract.ResponseJson);
        Assert.DoesNotContain(Erika, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(David, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("corr-self", json, StringComparison.Ordinal);
        Assert.Contains("\"selfSubmitted\":true", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task View_and_list_never_contain_reviewer_or_submitter_ids_or_reviewId()
    {
        var time = new ManualTime();
        using var service = Service(time, maxConcurrent: 4);
        const string correlation = "corr-privacy-secret-01";
        const string reviewId = "review-privacy-secret-01";
        var reviewed = await SubmitAsync(service, Erika, Pass, correlation);
        var waiting = await SubmitAsync(service, Erika, Pass, "corr-privacy-secret-02");

        var surfaces = new List<string>
        {
            JsonOf(service.Find(reviewed, Erika, isOperator: false)),
            JsonOf(service.ListPendingReviews(David)),
        };
        var result = await service.ReviewAsync(reviewed, David, ReviewDecision.Approve, reviewId, default);
        var replay = await service.ReviewAsync(reviewed, David, ReviewDecision.Approve, reviewId, default);
        surfaces.Add(JsonOf(result.View));
        surfaces.Add(JsonOf(replay.View));
        surfaces.Add(JsonOf(service.Find(reviewed, David, isOperator: true)));
        surfaces.Add(JsonOf(service.Find(waiting, David, isOperator: true)));
        surfaces.Add(JsonOf(service.ListPendingReviews(Erika)));

        foreach (var json in surfaces)
        {
            Assert.DoesNotContain(Erika, json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(David, json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("reviewId", json, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain(typeof(MissionView).GetProperties(), p => p.Name.Contains("ReviewId", StringComparison.Ordinal));
        Assert.DoesNotContain(typeof(PendingReviewView).GetProperties(), p => p.Name.Contains("ReviewId", StringComparison.Ordinal));
    }

    // ---- helpers ---------------------------------------------------------------------------------

    private static LocalIncidentEvaluator Local() =>
        new(new IncidentImprovementEngine(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml"))));

    private static CopilotDelegationService Service(ManualTime time, IMissionReviewWorkflow? reviews = null,
        IIncidentEvaluator? evaluator = null, int maxConcurrent = 1, int timeoutSeconds = 30) =>
        new(evaluator ?? Local(),
            Options.Create(new CopilotDelegationOptions
            {
                Enabled = true, MaxConcurrentMissions = maxConcurrent, MissionTimeoutSeconds = timeoutSeconds,
            }),
            reviews ?? new MafMissionReviewWorkflow(), time);

    private static DelegationRequest Request(string correlationId, string scenario) => new("INC-2042", correlationId, scenario);

    private static async Task<string> SubmitAsync(CopilotDelegationService service, string actor, string scenario,
        string correlationId = "corr-review-0001")
    {
        var result = service.Submit(actor, Request(correlationId, scenario));
        Assert.Equal(DelegationResultKind.Accepted, result.Kind);
        var id = result.Receipt!.MissionId;
        await service.WhenCompleted(id);
        return id;
    }

    private static string JsonOf<T>(T value) => JsonSerializer.Serialize(value, DelegationContract.ResponseJson);

    /// <summary>Test clock: only the wall clock is manual; timers keep the system default.</summary>
    internal sealed class ManualTime : TimeProvider
    {
        private readonly object _lock = new();
        private DateTimeOffset _now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() { lock (_lock) return _now; }

        public void Advance(TimeSpan by) { lock (_lock) _now += by; }
    }

    private sealed class ThrowingEvaluator : IIncidentEvaluator
    {
        public Task<IncidentImprovementReport> EvaluateAsync(string scenario, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("synthetic evaluator failure");
    }

    private sealed class CountingReviewWorkflow(IMissionReviewWorkflow inner) : IMissionReviewWorkflow
    {
        private int _started;
        public int Started => Volatile.Read(ref _started);

        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _started);
            return inner.StartAsync(missionId, scenario, cancellationToken);
        }
    }

    private sealed class ThrowingStartReviewWorkflow : IMissionReviewWorkflow
    {
        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("synthetic review workflow failure");
    }

    /// <summary>Holds CompleteAsync open until released and records whether the token it was given got cancelled.</summary>
    private sealed class GatedReviewWorkflow : IMissionReviewWorkflow
    {
        public List<GatedPendingReview> Pendings { get; } = [];

        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken)
        {
            var pending = new GatedPendingReview();
            lock (Pendings) Pendings.Add(pending);
            return Task.FromResult<IPendingReview>(pending);
        }
    }

    private sealed class GatedPendingReview : IPendingReview
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public bool TokenWasCancelled { get; private set; }
        public bool TokenCanBeCancelled { get; private set; }
        public void Release() => _gate.TrySetResult();

        public async Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken cancellationToken)
        {
            TokenCanBeCancelled = cancellationToken.CanBeCanceled;
            _entered.TrySetResult();
            await _gate.Task;
            TokenWasCancelled = cancellationToken.IsCancellationRequested;
            cancellationToken.ThrowIfCancellationRequested();
            return verified.Decision == ReviewDecision.Approve ? "APPROVED_NO_DEPLOYMENT" : "REJECTED";
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>Counts completions and disposals; optionally fails on completion, consuming itself like the MAF one.</summary>
    private sealed class FakeReviewWorkflow(bool completeThrows = false) : IMissionReviewWorkflow
    {
        public List<FakePendingReview> Pendings { get; } = [];

        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken)
        {
            var pending = new FakePendingReview(completeThrows);
            lock (Pendings) Pendings.Add(pending);
            return Task.FromResult<IPendingReview>(pending);
        }
    }

    private sealed class FakePendingReview(bool completeThrows) : IPendingReview
    {
        private int _completed, _disposed;
        public int Completed => Volatile.Read(ref _completed);
        public int Disposed => Volatile.Read(ref _disposed);

        public Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _completed) > 1) throw new InvalidOperationException("already completed");
            if (completeThrows) throw new InvalidOperationException("synthetic completion failure");
            return Task.FromResult(verified.Decision == ReviewDecision.Approve ? "APPROVED_NO_DEPLOYMENT" : "REJECTED");
        }

        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref _disposed);
            return ValueTask.CompletedTask;
        }
    }
}
