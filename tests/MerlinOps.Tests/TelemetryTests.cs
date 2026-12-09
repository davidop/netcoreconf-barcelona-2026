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

        var tags = Assert.Single(seen, t => (string?)t["merlinops.scenario"] == "incident-regression");
        Assert.Equal(["merlinops.decision", "merlinops.mission.status", "merlinops.scenario"], tags.Keys.Order().ToArray());
        Assert.Equal("COMPLETED", tags["merlinops.mission.status"]);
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
