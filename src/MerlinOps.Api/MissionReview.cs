using Microsoft.Agents.AI.Workflows;

namespace MerlinOps.Api;

/// <summary>Reviewer decision as already verified by the service. A decision never deploys anything.</summary>
public enum ReviewDecision { Approve, Reject }

/// <summary>Request raised at the HumanReview port. Carries identifiers and the technical gate result only.</summary>
public sealed record ReviewPortRequest(string MissionId, string Scenario, string TechnicalDecision);

/// <summary>Verified decision sent to the port. Carries the reviewer ROLE only, never an object ID or token.</summary>
public sealed record ReviewPortResponse(ReviewDecision Decision, string ReviewerRole);

public interface IMissionReviewWorkflow
{
    /// <summary>Starts the review workflow and returns once it is paused at the HumanReview port.</summary>
    Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken);
}

/// <summary>A review paused at the HumanReview port with a checkpoint. Safe to dispose at any time, repeatedly.</summary>
public interface IPendingReview : IAsyncDisposable
{
    /// <summary>Resumes from the checkpoint with a verified decision. Returns APPROVED_NO_DEPLOYMENT or REJECTED; a second call throws.</summary>
    Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken cancellationToken);
}

/// <summary>
/// Microsoft Agent Framework review workflow: ReviewRequest -> HumanReview RequestPort -> ReviewRecorder.
/// The port receives only a decision the service has already verified (authenticated reviewer, server-side
/// gates); this class never approves on its own. An approval is recorded as an outcome and deploys nothing.
/// Each pending review owns one in-memory CheckpointManager (run ID = mission ID), released on dispose.
/// </summary>
public sealed class MafMissionReviewWorkflow : IMissionReviewWorkflow
{
    internal const string PortId = "HumanReview";

    public async Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken cancellationToken)
    {
        Func<ReviewPortRequest, ReviewPortRequest> request = r => r;
        var requestExecutor = request.BindAsExecutor("ReviewRequest");
        var port = RequestPort.Create<ReviewPortRequest, ReviewPortResponse>(PortId);
        var recorder = new ReviewRecorder();

        var workflow = new WorkflowBuilder(requestExecutor)
            .WithName("mission-review")
            .AddEdge(requestExecutor, port)
            .AddEdge(port, recorder)
            .WithOutputFrom(recorder)
            .WithOpenTelemetry(activitySource: MerlinOpsTelemetry.WorkflowSource)
            .Build();

        var checkpointManager = CheckpointManager.CreateInMemory();
        ExternalRequest? pendingRequest = null;
        CheckpointInfo? checkpoint = null;

        // Do not stop at the RequestInfoEvent: the checkpoint that holds the pending request is taken at the
        // end of the super step that follows it. An earlier checkpoint would resume into a new request ID.
        await using (StreamingRun run = await InProcessExecution.RunStreamingAsync(
            workflow, new ReviewPortRequest(missionId, scenario, "PASS"), checkpointManager, missionId, cancellationToken))
        {
            await foreach (WorkflowEvent evt in run.WatchStreamAsync(cancellationToken))
            {
                ThrowIfFailed(evt);
                if (evt is WorkflowOutputEvent)
                    throw new InvalidOperationException("The review workflow produced an outcome before a human decision.");
                if (evt is RequestInfoEvent requestInfo && requestInfo.Request.PortInfo.PortId == PortId)
                    pendingRequest = requestInfo.Request;
                if (evt is SuperStepCompletedEvent superStep && superStep.CompletionInfo?.Checkpoint is { } cp)
                {
                    checkpoint = cp;
                    if (pendingRequest is not null) break;
                }
            }
        }

        if (pendingRequest is null)
            throw new InvalidOperationException("The review workflow did not pause at the HumanReview port.");
        if (checkpoint is null)
            throw new InvalidOperationException("The review workflow paused without a checkpoint.");

        return new PendingReview(workflow, checkpointManager, checkpoint, pendingRequest);
    }

    private static void ThrowIfFailed(WorkflowEvent evt)
    {
        if (evt is ExecutorFailedEvent or WorkflowErrorEvent)
            throw new InvalidOperationException("The review workflow failed: fail closed.");
    }

    private sealed class PendingReview(
        Workflow workflow, CheckpointManager checkpointManager, CheckpointInfo checkpoint, ExternalRequest request)
        : IPendingReview
    {
        private Workflow? _workflow = workflow;
        private CheckpointManager? _checkpointManager = checkpointManager;
        private int _completed;

        public async Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(verified);
            if (Interlocked.Exchange(ref _completed, 1) != 0)
                throw new InvalidOperationException("The review has already been completed.");
            var wf = _workflow ?? throw new ObjectDisposedException(nameof(PendingReview));
            var manager = _checkpointManager ?? throw new ObjectDisposedException(nameof(PendingReview));

            await using StreamingRun resumed = await InProcessExecution.ResumeStreamingAsync(
                wf, checkpoint, manager, cancellationToken);
            // Resuming re-raises the pending request with the same ID, so the stored request is still valid.
            await resumed.SendResponseAsync(request.CreateResponse(verified));
            await foreach (WorkflowEvent evt in resumed.WatchStreamAsync(cancellationToken))
            {
                ThrowIfFailed(evt);
                if (evt is WorkflowOutputEvent output && output.Data is string outcome)
                    return outcome;
            }
            throw new InvalidOperationException("The review workflow ended without an outcome.");
        }

        public ValueTask DisposeAsync()
        {
            _workflow = null;
            _checkpointManager = null;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Records the verified decision as a workflow output. It never deploys anything.</summary>
    [YieldsOutput(typeof(string))]
    private sealed class ReviewRecorder() : Executor<ReviewPortResponse>("ReviewRecorder")
    {
        public override async ValueTask HandleAsync(
            ReviewPortResponse response, IWorkflowContext context, CancellationToken cancellationToken = default)
        {
            string outcome = response.Decision == ReviewDecision.Approve ? "APPROVED_NO_DEPLOYMENT" : "REJECTED";
            await context.YieldOutputAsync(outcome, cancellationToken);
        }
    }
}
