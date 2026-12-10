using Microsoft.Agents.AI.Workflows;

// Real Microsoft Agent Framework fan-out execution with deterministic local specialists.
// No model invocation, Azure access, Teams messages or infrastructure writes occur here.
// Stage 1: MerlinOps plans. Stage 2: four specialist executors receive the plan in parallel.
// Actual AI planning, model routing and back-end policy enforcement remain separate future tasks.
Func<string, string> plan = request => "PLAN: Optimize Foundry model routing for " + request;
Func<string, string> telemetry = input => "TelemetryGuardian synthetic observation: p95=1850ms; " + input;
Func<string, string> finops = input => "FinOpsGuardian synthetic estimate: USD 0.42; " + input;
Func<string, string> quality = input => "QualityGuardian synthetic score: 0.94; " + input;
Func<string, string> governance = input => "GovernanceGuardian: server-side gates and verified human approval required; " + input;

var planner = plan.BindAsExecutor("MerlinOpsPlanner");
var guardians = new[]
{
    telemetry.BindAsExecutor("TelemetryGuardian"),
    finops.BindAsExecutor("FinOpsGuardian"),
    quality.BindAsExecutor("QualityGuardian"),
    governance.BindAsExecutor("GovernanceGuardian"),
};

var builder = new WorkflowBuilder(planner);
builder.AddFanOutEdge(planner, guardians)
       .WithOutputFrom(guardians);
var workflow = builder.Build();

await using Run run = await InProcessExecution.RunAsync(workflow, "SYNTHETIC_ONLY");

int guardianCompletions = 0;
foreach (WorkflowEvent evt in run.NewEvents)
{
    if (evt is ExecutorCompletedEvent completed)
    {
        Console.WriteLine($"{completed.ExecutorId}: {completed.Data}");
        if (completed.ExecutorId.EndsWith("Guardian", StringComparison.Ordinal)) guardianCompletions++;
    }
}

if (guardianCompletions != 4)
    throw new InvalidOperationException($"Expected four Guardian results, got {guardianCompletions}.");

Console.WriteLine("MAF_FANOUT_SMOKE_COMPLETE: 4 deterministic Guardian branches, no cloud operations.");

// Review-port smoke: a workflow pauses at a RequestPort until an external response arrives, and is resumed
// from a checkpoint in a second run. This is the pattern the API uses for verified human approval.
// The smoke sends "APPROVE" only to prove resumption; the API sends a response only after its own checks
// (authenticated reviewer, server-side gates). Nothing here approves anything or touches the cloud.
Func<string, string> reviewRequest = missionId => "REVIEW_REQUESTED:" + missionId;
var reviewRequestExecutor = reviewRequest.BindAsExecutor("ReviewRequest");
var humanReview = RequestPort.Create<string, string>("HumanReview");
var reviewRecorder = new ReviewRecorder();

var reviewWorkflow = new WorkflowBuilder(reviewRequestExecutor)
    .AddEdge(reviewRequestExecutor, humanReview)
    .AddEdge(humanReview, reviewRecorder)
    .WithOutputFrom(reviewRecorder)
    .Build();

var checkpointManager = CheckpointManager.CreateInMemory();
const string reviewRunId = "review-smoke-run";

ExternalRequest? pendingRequest = null;
CheckpointInfo? lastCheckpoint = null;

// Run 1: stream until the RequestPort raises its request and that super step checkpoints, keep both, then dispose.
await using (StreamingRun firstRun = await InProcessExecution.RunStreamingAsync(
    reviewWorkflow, "mission-smoke-1", checkpointManager, reviewRunId))
{
    await foreach (WorkflowEvent evt in firstRun.WatchStreamAsync())
    {
        if (evt is RequestInfoEvent requestInfo)
            pendingRequest = requestInfo.Request;
        if (evt is SuperStepCompletedEvent superStep && superStep.CompletionInfo?.Checkpoint is { } checkpoint)
        {
            lastCheckpoint = checkpoint;
            // The checkpoint taken at the end of the super step that raised the request holds the pending request.
            if (pendingRequest is not null) break;
        }
    }
}

if (pendingRequest is null)
    throw new InvalidOperationException("The HumanReview RequestPort did not raise a request.");
if (lastCheckpoint is null)
    throw new InvalidOperationException("No checkpoint was captured before the workflow paused.");

// Run 2: resume from the checkpoint, answer the pending request and read the workflow output.
string? reviewOutput = null;
await using (StreamingRun resumedRun = await InProcessExecution.ResumeStreamingAsync(
    reviewWorkflow, lastCheckpoint, checkpointManager))
{
    // Resuming re-raises the pending RequestInfoEvent with the same request id, so the stored request is still valid.
    await resumedRun.SendResponseAsync(pendingRequest.CreateResponse("APPROVE"));
    await foreach (WorkflowEvent evt in resumedRun.WatchStreamAsync())
    {
        if (evt is WorkflowOutputEvent output)
        {
            reviewOutput = output.Data as string;
            break;
        }
    }
}

if (reviewOutput != "APPROVED_NO_DEPLOYMENT")
    throw new InvalidOperationException($"Expected APPROVED_NO_DEPLOYMENT, got '{reviewOutput ?? "<none>"}'.");

Console.WriteLine("MAF_REVIEW_PORT_SMOKE_COMPLETE: paused at HumanReview, resumed from checkpoint, no auto-approval.");

// Records the reviewer decision as a workflow output. It never deploys anything.
// YieldsOutput is required: without it YieldOutputAsync throws "Expecting one of []".
[YieldsOutput(typeof(string))]
sealed class ReviewRecorder() : Executor<string>("ReviewRecorder")
{
    public override async ValueTask HandleAsync(string decision, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        string result = decision switch
        {
            "APPROVE" => "APPROVED_NO_DEPLOYMENT",
            "REJECT" => "REJECTED",
            _ => "REJECTED",
        };
        await context.YieldOutputAsync(result, cancellationToken);
    }
}
