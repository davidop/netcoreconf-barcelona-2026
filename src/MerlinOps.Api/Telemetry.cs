using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace MerlinOps.Api;

/// <summary>
/// OpenTelemetry for delegated missions. Spans and metrics carry scenario, decision, status and model
/// evidence only: never the caller's object ID, correlation ID, tokens, prompts or model text.
/// Export to Application Insights happens only when a connection string is configured.
/// </summary>
public static class MerlinOpsTelemetry
{
    public const string SourceName = "MerlinOps.Delegation";

    /// <summary>gen_ai spans and token metrics from Microsoft.Extensions.AI around real Foundry calls.</summary>
    public const string FoundrySourceName = "MerlinOps.Foundry";

    /// <summary>
    /// Microsoft Agent Framework workflow spans (invoke_workflow, executor.process, edge_group.process, message.send)
    /// for the deterministic Guardian graphs. MAF no longer emits workflow payload attributes, so synthetic
    /// executor input and output stay out of telemetry.
    /// </summary>
    public const string WorkflowSourceName = "MerlinOps.Workflows";

    public const string ConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    public static readonly ActivitySource Source = new(SourceName);

    /// <summary>Owned here and passed to <c>WithOpenTelemetry</c>; MAF does not dispose a caller-provided source.</summary>
    public static readonly ActivitySource WorkflowSource = new(WorkflowSourceName);
    private static readonly Meter Meter = new(SourceName);

    public static readonly Counter<long> Missions = Meter.CreateCounter<long>(
        "merlinops.missions", description: "Delegated missions by final status, scenario and technical decision.");

    /// <summary>Review attempts by decision and result only: never an identity, review ID or mission ID.</summary>
    public static readonly Counter<long> Reviews = Meter.CreateCounter<long>(
        "merlinops.mission.reviews", description: "Human review attempts on delegated missions by decision and result.");

    public static readonly Counter<long> ModelExplanations = Meter.CreateCounter<long>(
        "merlinops.model.explanations", description: "Foundry explanation outcomes by status and answering deployment.");

    /// <summary>Wires the Azure Monitor distro when (and only when) a connection string is present. Returns whether it did.</summary>
    public static bool AddAzureMonitorIfConfigured(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration[ConnectionStringKey];
        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        builder.Services.AddOpenTelemetry()
            .UseAzureMonitor(options => options.ConnectionString = connectionString)
            .WithTracing(tracing => tracing.AddSource(SourceName, FoundrySourceName, WorkflowSourceName))
            .WithMetrics(metrics => metrics.AddMeter(SourceName, FoundrySourceName));
        return true;
    }
}
