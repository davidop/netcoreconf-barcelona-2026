using System.Collections.Concurrent;
using System.Diagnostics;
using MerlinOps.Api;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// The review workflow pauses at a MAF RequestPort with an in-memory checkpoint and resumes only with a
/// decision the caller has already verified. Nothing here approves or deploys anything; data is SYNTHETIC.
/// </summary>
public sealed class MissionReviewWorkflowTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Start_pauses_at_the_human_review_port_with_a_checkpoint()
    {
        IMissionReviewWorkflow workflow = new MafMissionReviewWorkflow();

        // StartAsync returns without any outcome: there is no auto-approval path.
        var pending = await workflow.StartAsync("mission-pause-1", "incident-improvement", Ct);

        // Disposing without CompleteAsync, and disposing twice, must both be safe.
        await pending.DisposeAsync();
        await pending.DisposeAsync();
    }

    [Theory]
    [InlineData(ReviewDecision.Approve, "APPROVED_NO_DEPLOYMENT")]
    [InlineData(ReviewDecision.Reject, "REJECTED")]
    public async Task Complete_resumes_from_the_checkpoint_and_yields_the_outcome(ReviewDecision decision, string expected)
    {
        var pending = await new MafMissionReviewWorkflow().StartAsync("mission-complete-1", "incident-improvement", Ct);
        await using (pending)
        {
            Assert.Equal(expected, await pending.CompleteAsync(new(decision, "MerlinOps.Operator"), Ct));
        }

        // Disposing again after CompleteAsync is safe.
        await pending.DisposeAsync();
    }

    [Fact]
    public async Task Complete_twice_throws()
    {
        var pending = await new MafMissionReviewWorkflow().StartAsync("mission-twice-1", "incident-improvement", Ct);
        await using (pending)
        {
            await pending.CompleteAsync(new(ReviewDecision.Approve, "MerlinOps.Operator"), Ct);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => pending.CompleteAsync(new(ReviewDecision.Approve, "MerlinOps.Operator"), Ct));
        }
    }

    [Fact]
    public async Task Review_workflow_spans_carry_no_identity_or_payload()
    {
        var stopped = new ConcurrentBag<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == MerlinOpsTelemetry.WorkflowSourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add,
        };
        ActivitySource.AddActivityListener(listener);
        Activity.Current = null;
        using var root = new Activity("review-workflow-root").Start();

        var pending = await new MafMissionReviewWorkflow().StartAsync("mission-spans-1", "incident-improvement", Ct);
        await using (pending)
        {
            await pending.CompleteAsync(new(ReviewDecision.Approve, "MerlinOps.Operator"), Ct);
        }

        var mine = stopped.Where(a => a.TraceId == root.TraceId).ToArray();
        Assert.Contains(mine, a => a.DisplayName.Contains("mission-review", StringComparison.Ordinal));
        // MAF emits no payload attributes; this pins that no input, output or message content reaches telemetry.
        // Exact allow-list: MAF routing metadata tags that name a message by CLR type or executor ID, never content.
        string[] allowedMessageKeys = ["message.type", "message.source_id", "message.target_id"];
        var tags = mine.SelectMany(a => a.TagObjects).ToArray();
        foreach (var key in tags.Select(t => t.Key).Where(k => !allowedMessageKeys.Contains(k)))
        {
            Assert.DoesNotContain("input", key, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("output", key, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("message", key, StringComparison.OrdinalIgnoreCase);
        }
        // session.id carries the run ID, which is the opaque mission ID; reviewer identity must never appear.
        Assert.DoesNotContain(mine.SelectMany(a => a.TagObjects), t => t.Value?.ToString()?.Contains("MerlinOps.Operator") == true);
        // Every value, allow-listed keys included, must be free of scenario, decision and payload content.
        // The mission ID in session.id is the one opaque value allowed to appear.
        foreach (var forbidden in new[] { "incident-improvement", "Approve", "Reject", "ReviewDecision" })
            Assert.DoesNotContain(tags, t => t.Value?.ToString()?.Contains(forbidden, StringComparison.Ordinal) == true);
        // message.type holds a CLR type name only: no spaces, quotes, braces or JSON.
        foreach (var type in tags.Where(t => t.Key == "message.type").Select(t => t.Value?.ToString() ?? ""))
            Assert.Matches(@"^[A-Za-z0-9_.+`,\[\]]+$", type);
    }
}
