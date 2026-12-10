using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using MerlinOps.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// In-process listeners only: no exporter, no Application Insights, no network.
/// Checks that missions and Foundry explanations are observable and that no personal data leaves in telemetry.
/// </summary>
public sealed class TelemetryTests
{
    private const string Actor = "11111111-aaaa-4aaa-8aaa-000000000001";
    private static readonly ActivitySource CallerSource = new("MerlinOps.Tests.Caller");

    private static LocalIncidentEvaluator Local() =>
        new(new IncidentImprovementEngine(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml"))));

    private static CopilotDelegationService Service(IIncidentEvaluator evaluator) =>
        new(evaluator, Options.Create(new CopilotDelegationOptions { Enabled = true, MaxConcurrentMissions = 4, MissionTimeoutSeconds = 30 }));

    private static (ActivityListener Listener, ConcurrentBag<Activity> Stopped) Listen()
    {
        var stopped = new ConcurrentBag<Activity>();
        var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name is MerlinOpsTelemetry.SourceName or "MerlinOps.Tests.Caller",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add,
        };
        ActivitySource.AddActivityListener(listener);
        return (listener, stopped);
    }

    [Fact]
    public async Task Mission_span_joins_the_caller_trace_and_carries_the_decision_but_no_identity()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());
        const string correlation = "corr-telemetry-secret-1";

        string missionId, callerTrace, callerSpan;
        using (var caller = CallerSource.StartActivity("POST /api/integrations/copilot/mission")!)
        {
            callerTrace = caller.TraceId.ToHexString();
            callerSpan = caller.SpanId.ToHexString();
            missionId = service.Submit(Actor, new DelegationRequest("INC-2042", correlation, "incident-policy-block")).Receipt!.MissionId;
        }
        await service.WhenCompleted(missionId);

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.evaluate"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal(callerTrace, span.TraceId.ToHexString());
        Assert.Equal(callerSpan, span.ParentSpanId.ToHexString());
        Assert.Equal(callerTrace, service.Find(missionId, Actor, false)!.TraceId);
        Assert.Equal("DENY", span.GetTagItem("merlinops.decision"));
        Assert.Equal("BLOCKED", span.GetTagItem("merlinops.outcome"));
        Assert.Equal("COMPLETED", span.GetTagItem("merlinops.mission.status"));
        Assert.Equal("NOT_CONNECTED", span.GetTagItem("merlinops.model.status"));
        Assert.Equal(ActivityStatusCode.Ok, span.Status);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() is Actor or correlation);
    }

    [Fact]
    public async Task Without_a_caller_trace_the_mission_still_gets_its_own_trace()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());
        Activity.Current = null;

        var missionId = service.Submit(Actor, new DelegationRequest("INC-2042", "corr-telemetry-2", "incident-improvement")).Receipt!.MissionId;
        await service.WhenCompleted(missionId);

        var view = service.Find(missionId, Actor, false)!;
        Assert.Matches("^[0-9a-f]{32}$", view.TraceId);
        Assert.Contains(stopped, a => (string?)a.GetTagItem("merlinops.mission.id") == missionId && a.GetTagItem("merlinops.decision") as string == "PASS");
    }

    [Fact]
    public async Task Explanation_span_records_model_evidence_but_never_the_model_text()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        const string secretText = "Texto del modelo que no debe ir a telemetría.";
        var options = new FoundryOptions
        {
            Enabled = true, Endpoint = "https://example-resource.openai.azure.com/openai/v1/", TenantId = Guid.Empty.ToString(),
        };
        var explainer = new FoundryModelExplainer(options, d => d == options.PrimaryDeployment
            ? FoundryAdapterTests.FakeChatClient.Throws(401)
            : FoundryAdapterTests.FakeChatClient.Answer(secretText));
        var report = await Local().EvaluateAsync("incident-improvement", CancellationToken.None);

        using (var caller = CallerSource.StartActivity("explain-test")!)
        {
            await explainer.ExplainAsync(report, CancellationToken.None);
            var span = Assert.Single(stopped, a => a.OperationName == "merlinops.model.explain" && a.ParentSpanId == caller.SpanId);
            Assert.Equal(FoundryModelExplainer.LiveStatus, span.GetTagItem("merlinops.model.status"));
            Assert.Equal(options.FallbackDeployment, span.GetTagItem("merlinops.model.name"));
            Assert.Equal(true, span.GetTagItem("merlinops.model.fallback_used"));
            Assert.Equal($"{options.PrimaryDeployment}:HTTP_401,{options.FallbackDeployment}:OK", span.GetTagItem("merlinops.model.attempts"));
            Assert.Equal(120, span.GetTagItem("merlinops.model.input_tokens"));
            Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString()?.Contains("modelo") == true);
        }
    }

    [Fact]
    public async Task Mission_counter_is_tagged_by_scenario_status_and_decision_only()
    {
        var seen = new ConcurrentBag<Dictionary<string, object?>>();
        using var meters = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == MerlinOpsTelemetry.SourceName && instrument.Name == "merlinops.missions")
                    l.EnableMeasurementEvents(instrument);
            },
        };
        meters.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            seen.Add(tags.ToArray().ToDictionary(t => t.Key, t => t.Value)));
        meters.Start();
        using var service = Service(Local());

        var missionId = service.Submit(Actor, new DelegationRequest("INC-2042", "corr-telemetry-3", "incident-regression")).Receipt!.MissionId;
        await service.WhenCompleted(missionId);

        // The meter is process-wide and other test classes complete incident-regression missions in
        // parallel, so assert on every measurement rather than expecting a single one.
        Assert.Contains(seen, t => (string?)t["merlinops.scenario"] == "incident-regression"
            && (string?)t["merlinops.mission.status"] == "COMPLETED");
        Assert.All(seen, t => Assert.Equal(["merlinops.decision", "merlinops.mission.status", "merlinops.scenario"],
            t.Keys.Order(StringComparer.Ordinal).ToArray()));
    }

    private const string Reviewer = "22222222-bbbb-4bbb-8bbb-000000000002";
    private const string ReviewId = "review-telemetry-secret-1";

    private static async Task<string> SubmitPassAsync(CopilotDelegationService service, string correlation)
    {
        var id = service.Submit(Actor, new DelegationRequest("INC-2042", correlation, "incident-improvement")).Receipt!.MissionId;
        await service.WhenCompleted(id);
        return id;
    }

    [Fact]
    public async Task Pass_evaluation_span_tags_human_approval_REQUESTED()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());

        var missionId = await SubmitPassAsync(service, "corr-telemetry-pass-1");

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.evaluate"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal("PASS", span.GetTagItem("merlinops.decision"));
        Assert.Equal("REQUESTED", span.GetTagItem("merlinops.human_approval"));
        Assert.Equal("AWAITING_HUMAN_REVIEW", span.GetTagItem("merlinops.outcome"));
    }

    [Fact]
    public async Task Review_span_joins_the_caller_trace_and_carries_no_identity()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());
        var missionId = await SubmitPassAsync(service, "corr-telemetry-review-1");

        string callerTrace, callerSpan;
        using (var caller = CallerSource.StartActivity("POST /api/integrations/copilot/mission/review")!)
        {
            callerTrace = caller.TraceId.ToHexString();
            callerSpan = caller.SpanId.ToHexString();
            var result = await service.ReviewAsync(missionId, Reviewer, ReviewDecision.Approve, ReviewId, CancellationToken.None);
            Assert.Equal(ReviewResultKind.Reviewed, result.Kind);
        }

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.review"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal(callerTrace, span.TraceId.ToHexString());
        Assert.Equal(callerSpan, span.ParentSpanId.ToHexString());
        Assert.Equal(ActivityStatusCode.Ok, span.Status);
        var tags = span.TagObjects.ToDictionary(t => t.Key, t => t.Value);
        Assert.Equal(
            ["merlinops.cloud_writes_enabled", "merlinops.human_approval", "merlinops.mission.id", "merlinops.outcome",
             "merlinops.review.decision", "merlinops.review.result"],
            tags.Keys.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(missionId, tags["merlinops.mission.id"]);
        Assert.Equal("APPROVE", tags["merlinops.review.decision"]);
        Assert.Equal("REVIEWED", tags["merlinops.review.result"]);
        Assert.Equal("APPROVED", tags["merlinops.human_approval"]);
        Assert.Equal("APPROVED_NO_DEPLOYMENT", tags["merlinops.outcome"]);
        Assert.Equal(false, tags["merlinops.cloud_writes_enabled"]);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() is Actor or Reviewer or ReviewId or "corr-telemetry-review-1");
    }

    [Fact]
    public async Task Self_review_is_recorded_without_identity()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());
        var missionId = await SubmitPassAsync(service, "corr-telemetry-self-1");

        var result = await service.ReviewAsync(missionId, Actor, ReviewDecision.Approve, ReviewId, CancellationToken.None);

        Assert.Equal(ReviewResultKind.SelfReview, result.Kind);
        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.review"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal("SELF_REVIEW", span.GetTagItem("merlinops.review.result"));
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Null(span.GetTagItem("merlinops.outcome"));
        Assert.Null(span.GetTagItem("merlinops.human_approval"));
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() is Actor or Reviewer or ReviewId);
    }

    [Fact]
    public async Task Unknown_mission_review_is_recorded_as_NOT_FOUND_without_echoing_the_input()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());

        string callerSpan;
        using (var caller = CallerSource.StartActivity("review-not-found-test")!)
        {
            callerSpan = caller.SpanId.ToHexString();
            var result = await service.ReviewAsync("msn-does-not-exist", Reviewer, ReviewDecision.Reject, ReviewId, CancellationToken.None);
            Assert.Equal(ReviewResultKind.NotFound, result.Kind);
        }

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.review"
            && a.ParentSpanId.ToHexString() == callerSpan);
        Assert.Equal("NOT_FOUND", span.GetTagItem("merlinops.review.result"));
        Assert.Equal("REJECT", span.GetTagItem("merlinops.review.decision"));
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() == "msn-does-not-exist");
    }

    [Fact]
    public async Task Replayed_review_is_an_Ok_span()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = Service(Local());
        var missionId = await SubmitPassAsync(service, "corr-telemetry-replay-1");
        await service.ReviewAsync(missionId, Reviewer, ReviewDecision.Approve, ReviewId, CancellationToken.None);

        var result = await service.ReviewAsync(missionId, Reviewer, ReviewDecision.Approve, ReviewId, CancellationToken.None);

        Assert.Equal(ReviewResultKind.Replayed, result.Kind);
        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.review"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId
            && (string?)a.GetTagItem("merlinops.review.result") == "REPLAYED");
        Assert.Equal(ActivityStatusCode.Ok, span.Status);
    }

    [Fact]
    public async Task Review_that_throws_ends_the_span_as_FAILED_with_the_type_name_only_and_propagates()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = new CopilotDelegationService(Local(),
            Options.Create(new CopilotDelegationOptions { Enabled = true, MaxConcurrentMissions = 4, MissionTimeoutSeconds = 30 }),
            new ThrowingCompleteWorkflow());
        var missionId = await SubmitPassAsync(service, "corr-telemetry-throw-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReviewAsync(missionId, Reviewer, ReviewDecision.Approve, ReviewId, CancellationToken.None));

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.review"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal("FAILED", span.GetTagItem("merlinops.review.result"));
        Assert.Equal(nameof(InvalidOperationException), span.GetTagItem("error.type"));
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString()?.Contains("synthetic secret failure") == true);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() is Actor or Reviewer or ReviewId);
        Assert.DoesNotContain("synthetic secret failure", span.StatusDescription ?? "");
    }

    [Fact]
    public async Task Review_counter_is_tagged_by_decision_and_result_only()
    {
        var seen = new ConcurrentBag<Dictionary<string, object?>>();
        using var meters = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == MerlinOpsTelemetry.SourceName && instrument.Name == "merlinops.mission.reviews")
                    l.EnableMeasurementEvents(instrument);
            },
        };
        meters.SetMeasurementEventCallback<long>((_, _, tags, _) =>
            seen.Add(tags.ToArray().ToDictionary(t => t.Key, t => t.Value)));
        meters.Start();
        using var service = Service(Local());
        var missionId = await SubmitPassAsync(service, "corr-telemetry-counter-1");

        await service.ReviewAsync(missionId, Reviewer, ReviewDecision.Reject, ReviewId, CancellationToken.None);

        // Other test classes review in parallel, so assert on every measurement rather than a single one.
        Assert.Contains(seen, t => (string?)t["merlinops.review.result"] == "REVIEWED" && (string?)t["merlinops.review.decision"] == "REJECT");
        Assert.All(seen, t => Assert.Equal(["merlinops.review.decision", "merlinops.review.result"], t.Keys.Order(StringComparer.Ordinal).ToArray()));
    }

    [Fact]
    public async Task Review_start_failure_tags_the_evaluation_span_with_the_type_name_only()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;
        using var service = new CopilotDelegationService(Local(),
            Options.Create(new CopilotDelegationOptions { Enabled = true, MaxConcurrentMissions = 4, MissionTimeoutSeconds = 30 }),
            new ThrowingStartWorkflow());

        var missionId = await SubmitPassAsync(service, "corr-telemetry-start-1");

        var span = Assert.Single(stopped, a => a.OperationName == "merlinops.mission.evaluate"
            && (string?)a.GetTagItem("merlinops.mission.id") == missionId);
        Assert.Equal("FAILED", span.GetTagItem("merlinops.review.start"));
        Assert.Equal(nameof(InvalidOperationException), span.GetTagItem("error.type"));
        Assert.Equal("NOT_REQUESTED", span.GetTagItem("merlinops.human_approval"));
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString()?.Contains("synthetic start failure") == true);
        Assert.DoesNotContain(span.TagObjects, t => t.Value?.ToString() is Actor or Reviewer or ReviewId or "corr-telemetry-start-1");
    }

    private sealed class ThrowingStartWorkflow : IMissionReviewWorkflow
    {
        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("synthetic start failure");
    }

    private sealed class ThrowingCompleteWorkflow : IMissionReviewWorkflow
    {
        public Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken) =>
            Task.FromResult<IPendingReview>(new ThrowingPending());
    }

    private sealed class ThrowingPending : IPendingReview
    {
        public Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("synthetic secret failure");

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Fact]
    public void Exporter_is_wired_only_when_a_connection_string_is_configured()
    {
        var without = WebApplication.CreateBuilder();
        without.Configuration[MerlinOpsTelemetry.ConnectionStringKey] = "";
        Assert.False(MerlinOpsTelemetry.AddAzureMonitorIfConfigured(without));

        var with = WebApplication.CreateBuilder();
        // Placeholder only; the app is never built, so nothing is sent.
        with.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [MerlinOpsTelemetry.ConnectionStringKey] = "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://example.invalid/",
        });
        Assert.True(MerlinOpsTelemetry.AddAzureMonitorIfConfigured(with));
    }
}
