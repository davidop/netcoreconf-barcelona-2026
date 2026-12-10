using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace MerlinOps.Api;

/// <summary>
/// An in-flight local MAF run whose events can be read while the workflow is still producing them.
/// Readers resume after any sequence number (SSE Last-Event-ID). Events stay SIMULATED and SYNTHETIC.
/// </summary>
public sealed class LiveRun(string id, string scenario)
{
    private readonly object _gate = new();
    private readonly List<MissionEvent> _events = [];
    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _finished;

    public string Id { get; } = id;
    public string Scenario { get; } = scenario;
    public string Mode => "SIMULATED";
    public string Status { get; private set; } = "RUNNING";

    public void Append(MissionEvent missionEvent)
    {
        lock (_gate)
        {
            if (_finished) throw new InvalidOperationException("Run already finished.");
            var expected = _events.Count + 1;
            if (missionEvent.Sequence != expected)
                throw new InvalidOperationException($"Out-of-order event {missionEvent.Sequence}; expected {expected}. Fail closed.");
            _events.Add(missionEvent);
            Signal();
        }
    }

    public void Finish(string status)
    {
        lock (_gate)
        {
            if (_finished) return;
            Status = status;
            _finished = true;
            Signal();
        }
    }

    /// <summary>Appends a fail-closed terminal event (if possible) and finishes the run as FAILED.</summary>
    public void Fail()
    {
        lock (_gate)
        {
            if (_finished) return;
            _events.Add(new MissionEvent(_events.Count + 1, "mission.failed", "MerlinOps",
                "MAF workflow failed. Fail closed: no approval and no deployment.", "DENY", null, _events.LastOrDefault()?.TraceId));
            Status = "FAILED";
            _finished = true;
            Signal();
        }
    }

    public async IAsyncEnumerable<MissionEvent> ReadAsync(int afterSequence,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var next = Math.Max(0, afterSequence);
        while (true)
        {
            MissionEvent[] batch;
            bool finished;
            Task changed;
            lock (_gate)
            {
                batch = next < _events.Count ? _events.GetRange(next, _events.Count - next).ToArray() : [];
                finished = _finished;
                changed = _changed.Task;
            }
            foreach (var missionEvent in batch)
            {
                next = missionEvent.Sequence;
                yield return missionEvent;
            }
            if (batch.Length > 0) continue;
            if (finished) yield break;
            await changed.WaitAsync(cancellationToken);
        }
    }

    private void Signal()
    {
        var previous = _changed;
        _changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        previous.TrySetResult();
    }
}

/// <summary>
/// Starts local MAF runs in the background and keeps them readable while they execute.
/// Finished runs are persisted to SQLite and later served from there. Developer surface only:
/// the hosted DelegationOnly surface never exposes /api/runs.
/// </summary>
public sealed class LiveRunFeed(MafSimulationEngine engine, SqliteRunStore store, IHostApplicationLifetime lifetime,
    ILogger<LiveRunFeed> logger)
{
    public const int MaxRunsInFlight = 4;
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<string, LiveRun> _runs = new(StringComparer.Ordinal);
    private int _inFlight;

    public LiveRun? Find(string id) => _runs.TryGetValue(id, out var run) ? run : null;

    /// <summary>Returns null when too many runs are already executing.</summary>
    public LiveRun? Start(string scenario)
    {
        if (Interlocked.Increment(ref _inFlight) > MaxRunsInFlight)
        {
            Interlocked.Decrement(ref _inFlight);
            return null;
        }
        var run = new LiveRun(Guid.NewGuid().ToString("N"), scenario);
        _runs[run.Id] = run;
        var stopping = lifetime.ApplicationStopping;
        _ = Task.Run(async () =>
        {
            try
            {
                var snapshot = await engine.ExecuteAsync(scenario, run.Append, run.Id, stopping);
                await store.SaveAsync(snapshot, stopping);
                run.Finish(snapshot.Status);
            }
            catch (Exception ex)
            {
                // Exception type only: messages could carry data that must not reach logs.
                logger.LogWarning("Streamed MAF run {RunId} failed: {Error}", run.Id, ex.GetType().Name);
                run.Fail();
            }
            finally
            {
                Interlocked.Decrement(ref _inFlight);
                try { await Task.Delay(Retention, stopping); } catch (OperationCanceledException) { }
                _runs.TryRemove(run.Id, out _);
            }
        }, CancellationToken.None);
        return run;
    }
}

/// <summary>SSE framing for Mission Control: event "mission" with id = sequence, then a final "complete".</summary>
public static class MissionStream
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Sent as SSE <c>retry:</c> on the first frame, so a dropped EventSource reconnects in 1 s on stage instead of the browser default (about 3 s).</summary>
    public static readonly TimeSpan ReconnectionInterval = TimeSpan.FromSeconds(1);

    public static int ParseLastEventId(string? header) =>
        int.TryParse(header, out var sequence) && sequence > 0 ? sequence : 0;

    /// <param name="pacing">Presentational delay between events for the stage; it is not workflow latency.</param>
    public static async IAsyncEnumerable<SseItem<string>> FramesAsync(string mode, IAsyncEnumerable<MissionEvent> events,
        TimeSpan pacing, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var first = true;
        await foreach (var missionEvent in events.WithCancellation(cancellationToken))
        {
            if (!first && pacing > TimeSpan.Zero) await Task.Delay(pacing, cancellationToken);
            yield return new SseItem<string>(JsonSerializer.Serialize(new { mode, missionEvent }, Json), "mission")
            {
                EventId = missionEvent.Sequence.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ReconnectionInterval = first ? ReconnectionInterval : null,
            };
            first = false;
        }
        yield return new SseItem<string>("{}", "complete");
    }

    public static async IAsyncEnumerable<MissionEvent> After(IReadOnlyList<MissionEvent> events, int afterSequence)
    {
        foreach (var missionEvent in events)
            if (missionEvent.Sequence > afterSequence) yield return missionEvent;
        await Task.CompletedTask;
    }
}
