using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MerlinOps.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Workflow and agent OpenTelemetry (in-process listeners only, no exporter) and
/// real-time SSE delivery of MAF events with Last-Event-ID resume. All data stays SYNTHETIC.
/// </summary>
public sealed class WorkflowStreamingTests
{
    private static PolicyEngine Policy() => new(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml"));

    private static (ActivityListener Listener, ConcurrentBag<Activity> Stopped) Listen(string source)
    {
        var stopped = new ConcurrentBag<Activity>();
        var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add,
        };
        ActivitySource.AddActivityListener(listener);
        return (listener, stopped);
    }

    [Fact]
    public async Task Maf_guardian_workflow_emits_executor_spans_without_payloads()
    {
        var (listener, stopped) = Listen(MerlinOpsTelemetry.WorkflowSourceName);
        using var _ = listener;
        Activity.Current = null;

        using (var root = new Activity("workflow-test-root").Start())
        {
            await new MafSimulationEngine(Policy()).ExecuteAsync("finops-success");
            var mine = stopped.Where(a => a.TraceId == root.TraceId).ToArray();

            var executors = mine.Where(a => a.OperationName.StartsWith("executor.process", StringComparison.Ordinal)).ToArray();
            Assert.True(executors.Length >= 5, $"Expected planner + 4 Guardian executor spans, got {executors.Length}.");
            Assert.Contains(mine, a => a.OperationName.StartsWith("invoke_workflow", StringComparison.Ordinal));
            // Workflow payload attributes are not emitted: synthetic Guardian output never reaches telemetry.
            Assert.DoesNotContain(mine.SelectMany(a => a.TagObjects), t => t.Value?.ToString()?.Contains("USD 0.42") == true);
        }
    }

    [Fact]
    public async Task Incident_workflow_versions_are_instrumented_too()
    {
        var (listener, stopped) = Listen(MerlinOpsTelemetry.WorkflowSourceName);
        using var _ = listener;
        Activity.Current = null;
        using var root = new Activity("incident-workflow-root").Start();

        await new IncidentImprovementEngine(Policy()).CompareAsync("incident-improvement");

        Assert.Contains(stopped, a => a.TraceId == root.TraceId && a.OperationName.StartsWith("executor.process", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Explainer_agent_emits_an_invoke_agent_span_without_model_text()
    {
        var (listener, stopped) = Listen(MerlinOpsTelemetry.FoundrySourceName);
        using var _ = listener;
        const string secretText = "Explicación del modelo que no debe ir a telemetría.";
        var options = new FoundryOptions
        {
            Enabled = true, Endpoint = "https://example-resource.openai.azure.com/openai/v1/", TenantId = Guid.Empty.ToString(),
        };
        var explainer = new FoundryModelExplainer(options, _ => FoundryAdapterTests.FakeChatClient.Answer(secretText));
        var report = await new LocalIncidentEvaluator(new IncidentImprovementEngine(Policy()))
            .EvaluateAsync("incident-improvement", CancellationToken.None);
        Activity.Current = null;
        using var root = new Activity("explainer-root").Start();

        var evidence = await explainer.ExplainAsync(report, CancellationToken.None);

        Assert.Equal(FoundryModelExplainer.LiveStatus, evidence.Status);
        var mine = stopped.Where(a => a.TraceId == root.TraceId).ToArray();
        var agentSpan = Assert.Single(mine, a => a.DisplayName.StartsWith("invoke_agent MerlinExplainer", StringComparison.Ordinal));
        Assert.Equal("MerlinExplainer", agentSpan.GetTagItem("gen_ai.agent.name"));
        Assert.DoesNotContain(mine.SelectMany(a => a.TagObjects), t => t.Value?.ToString()?.Contains("telemetría") == true);
    }

    [Theory]
    [InlineData("finops-success")]
    [InlineData("policy-block")]
    [InlineData("quality-rollback")]
    public async Task Engine_publishes_each_event_as_it_happens_in_snapshot_order(string scenario)
    {
        var published = new List<MissionEvent>();
        var run = await new MafSimulationEngine(Policy()).ExecuteAsync(scenario, published.Add, runId: "run-under-test");

        Assert.Equal("run-under-test", run.Id);
        Assert.Equal(run.Events, published);
        Assert.Equal(Enumerable.Range(1, published.Count), published.Select(e => e.Sequence));
    }

    [Fact]
    public async Task Live_run_resumes_after_a_sequence_and_waits_for_new_events_until_finished()
    {
        var run = new LiveRun("run-1", "finops-success");
        run.Append(new MissionEvent(1, "mission.started", "MerlinOps", "a"));
        run.Append(new MissionEvent(2, "plan.created", "MerlinOps", "b"));

        var read = new List<int>();
        var reader = Task.Run(async () =>
        {
            await foreach (var e in run.ReadAsync(afterSequence: 1, CancellationToken.None)) read.Add(e.Sequence);
        });

        await Task.Delay(50);
        Assert.False(reader.IsCompleted, "Reader must wait for more events while the run is in progress.");
        run.Append(new MissionEvent(3, "agent.completed", "TelemetryGuardian", "c"));
        run.Finish("COMPLETED");
        await reader.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([2, 3], read);
        Assert.Equal("COMPLETED", run.Status);
    }

    private static WebApplicationFactory<Program> Factory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting("MerlinOps:StreamPacingMs", "0"));

    private static List<(string? Id, string Event, string Data)> ParseSse(string body)
    {
        var frames = new List<(string?, string, string)>();
        foreach (var block in body.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            string? id = null, evt = "message", data = "";
            foreach (var line in block.Split('\n'))
            {
                if (line.StartsWith("id: ", StringComparison.Ordinal)) id = line[4..];
                else if (line.StartsWith("event: ", StringComparison.Ordinal)) evt = line[7..];
                else if (line.StartsWith("data: ", StringComparison.Ordinal)) data += line[6..];
            }
            frames.Add((id, evt, data));
        }
        return frames;
    }

    private static async Task<string> StartStreamedRun(HttpClient client, string scenario)
    {
        var response = await client.PostAsJsonAsync("/api/runs/maf-stream", new { scenario });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SIMULATED", body.GetProperty("mode").GetString());
        Assert.Equal("RUNNING", body.GetProperty("status").GetString());
        return body.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Streamed_run_delivers_sequenced_simulated_events_and_completes()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var id = await StartStreamedRun(client, "policy-block");

        var response = await client.GetAsync($"/api/runs/{id}/stream");
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        var frames = ParseSse(await response.Content.ReadAsStringAsync());

        var missions = frames.Where(f => f.Event == "mission").ToArray();
        Assert.Equal("complete", frames[^1].Event);
        Assert.Equal(Enumerable.Range(1, missions.Length).Select(i => i.ToString()), missions.Select(f => f.Id));
        foreach (var frame in missions)
        {
            using var doc = JsonDocument.Parse(frame.Data);
            Assert.Equal("SIMULATED", doc.RootElement.GetProperty("mode").GetString());
            Assert.Equal(int.Parse(frame.Id!), doc.RootElement.GetProperty("missionEvent").GetProperty("sequence").GetInt32());
        }
        Assert.Contains(missions, f => f.Data.Contains("\"gate\":\"DENY\""));
        Assert.DoesNotContain(missions, f => f.Data.Contains("approval.simulated"));
    }

    [Fact]
    public async Task Last_event_id_resumes_without_repeating_events()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var id = await StartStreamedRun(client, "finops-success");
        var all = ParseSse(await client.GetStringAsync($"/api/runs/{id}/stream")).Where(f => f.Event == "mission").ToArray();

        using var resume = new HttpRequestMessage(HttpMethod.Get, $"/api/runs/{id}/stream");
        resume.Headers.Add("Last-Event-ID", "3");
        var resumed = ParseSse(await (await client.SendAsync(resume)).Content.ReadAsStringAsync());

        Assert.Equal(all.Skip(3).Select(f => f.Id), resumed.Where(f => f.Event == "mission").Select(f => f.Id));
        Assert.Equal("complete", resumed[^1].Event);
    }

    [Fact]
    public async Task First_frame_asks_the_browser_to_reconnect_within_a_second()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var id = await StartStreamedRun(client, "finops-success");
        var blocks = (await client.GetStringAsync($"/api/runs/{id}/stream")).Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("retry: 1000", blocks[0].Split('\n'));
        Assert.All(blocks.Skip(1), block => Assert.DoesNotContain("retry:", block));
    }

    [Fact]
    public async Task Stored_runs_still_stream_and_unknown_runs_are_not_found()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/runs/maf-simulate", new { scenario = "quality-rollback" });
        var run = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = run.GetProperty("id").GetString();

        var frames = ParseSse(await client.GetStringAsync($"/api/runs/{id}/stream"));
        Assert.Equal(run.GetProperty("events").GetArrayLength(), frames.Count(f => f.Event == "mission"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/runs/does-not-exist/stream")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/runs/maf-stream", new { scenario = "unknown" })).StatusCode);
    }
}
