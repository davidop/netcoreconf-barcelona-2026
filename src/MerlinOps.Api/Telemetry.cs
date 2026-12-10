using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace MerlinOps.Api;

/// <summary>
/// OpenTelemetry for delegated missions. Spans and metrics carry scenario, decision, status and model
/// evidence only: never the caller's object ID, correlation ID, tokens, prompts or model text.
/// Export to Application Insights happens only when a connection string is configured, and to the local Aspire
/// dashboard only when the OTLP endpoint is loopback.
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

    /// <summary>Set by the Aspire AppHost for its local dashboard; also read by the OTLP exporter itself.</summary>
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    private static readonly string[] SignalEndpointKeys = ["OTEL_EXPORTER_OTLP_TRACES_ENDPOINT", "OTEL_EXPORTER_OTLP_METRICS_ENDPOINT"];

    /// <summary>True only for an absolute http(s) URI whose host is localhost or a loopback IP.</summary>
    public static bool IsLoopbackOtlpEndpoint(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        return uri.IsLoopback;
    }

    /// <summary>
    /// Local Aspire dashboard export (docs/aspire-dashboard.md). Wires OTLP traces and metrics for the same sources
    /// as Application Insights, but only when every configured OTLP endpoint is loopback: a remote collector is
    /// ignored (fail-closed) so this path can never ship telemetry off the machine without a security review.
    /// Logs are not exported. Returns whether it wired the exporter.
    /// </summary>
    public static bool AddLocalOtlpExportIfConfigured(WebApplicationBuilder builder)
    {
        if (!IsLoopbackOtlpEndpoint(builder.Configuration[OtlpEndpointKey])) return false;
        foreach (var key in SignalEndpointKeys)
        {
            var value = builder.Configuration[key];
            if (!string.IsNullOrWhiteSpace(value) && !IsLoopbackOtlpEndpoint(value)) return false;
        }

        // The Azure Monitor distro already instruments requests; adding it twice would duplicate request spans.
        var azureMonitorWired = !string.IsNullOrWhiteSpace(builder.Configuration[ConnectionStringKey]);
        builder.Services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing.AddSource(SourceName, FoundrySourceName, WorkflowSourceName);
                if (!azureMonitorWired)
                    tracing.AddAspNetCoreInstrumentation(o => o.Filter = context => !context.Request.Path.StartsWithSegments("/health"));
                tracing.AddOtlpExporter();
            })
            .WithMetrics(metrics => metrics.AddMeter(SourceName, FoundrySourceName).AddOtlpExporter());
        return true;
    }
}
