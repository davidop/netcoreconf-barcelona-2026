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

    public const string ConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    public static readonly ActivitySource Source = new(SourceName);
    private static readonly Meter Meter = new(SourceName);

    public static readonly Counter<long> Missions = Meter.CreateCounter<long>(
        "merlinops.missions", description: "Delegated missions by final status, scenario and technical decision.");

    public static readonly Counter<long> ModelExplanations = Meter.CreateCounter<long>(
        "merlinops.model.explanations", description: "Foundry explanation outcomes by status and answering deployment.");

    /// <summary>Wires the Azure Monitor distro when (and only when) a connection string is present. Returns whether it did.</summary>
    public static bool AddAzureMonitorIfConfigured(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration[ConnectionStringKey];
        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        builder.Services.AddOpenTelemetry()
            .UseAzureMonitor(options => options.ConnectionString = connectionString)
            .WithTracing(tracing => tracing.AddSource(SourceName, FoundrySourceName))
            .WithMetrics(metrics => metrics.AddMeter(SourceName, FoundrySourceName));
        return true;
    }
}
