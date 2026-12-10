using System.Collections.Concurrent;
using MerlinOps.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;
using Xunit;

namespace MerlinOps.Tests;

/// <summary>
/// Local Aspire dashboard export: OTLP goes only to a loopback endpoint (the dashboard the AppHost starts).
/// The receiver below is an in-process Kestrel listener on 127.0.0.1; nothing leaves the machine.
/// </summary>
public sealed class LocalDashboardTelemetryTests
{
    [Theory]
    [InlineData("http://localhost:4318", true)]
    [InlineData("https://localhost:21123", true)]
    [InlineData("http://127.0.0.1:4317", true)]
    [InlineData("http://[::1]:4317", true)]
    [InlineData("https://otel-collector.example.com:4317", false)]
    [InlineData("http://localhost.example.com:4317", false)]
    [InlineData("http://10.0.0.4:4317", false)]
    [InlineData("localhost:4317", false)]
    [InlineData("not a uri", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_loopback_endpoints_count_as_the_local_dashboard(string? endpoint, bool expected) =>
        Assert.Equal(expected, MerlinOpsTelemetry.IsLoopbackOtlpEndpoint(endpoint));

    [Fact]
    public void Without_an_OTLP_endpoint_nothing_is_wired()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[MerlinOpsTelemetry.OtlpEndpointKey] = "";

        Assert.False(MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured(builder));
        using var app = builder.Build();
        Assert.Null(app.Services.GetService<TracerProvider>());
    }

    [Fact]
    public void A_remote_OTLP_endpoint_is_ignored_fail_closed()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [MerlinOpsTelemetry.OtlpEndpointKey] = "https://otel-collector.example.invalid:4317",
        });

        Assert.False(MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured(builder));
        using var app = builder.Build();
        Assert.Null(app.Services.GetService<TracerProvider>());
    }

    [Theory]
    [InlineData("OTEL_EXPORTER_OTLP_TRACES_ENDPOINT")]
    [InlineData("OTEL_EXPORTER_OTLP_METRICS_ENDPOINT")]
    public void A_remote_signal_specific_endpoint_disables_export_even_with_a_loopback_base(string signalKey)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [MerlinOpsTelemetry.OtlpEndpointKey] = "http://localhost:4318",
            [signalKey] = "https://otel-collector.example.invalid/v1/signal",
        });

        Assert.False(MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured(builder));
        using var app = builder.Build();
        Assert.Null(app.Services.GetService<TracerProvider>());
    }

    [Theory]
    [InlineData("http://localhost:4318", true)]
    [InlineData("https://otel-collector.example.invalid:4317", false)]
    [InlineData("", false)]
    public void The_API_wires_the_local_export_from_its_configuration(string endpoint, bool wired)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting(MerlinOpsTelemetry.OtlpEndpointKey, endpoint));

        Assert.Equal(wired, factory.Services.GetService<TracerProvider>() is not null);
    }

    [Fact]
    public async Task Workflow_and_mission_spans_reach_a_loopback_OTLP_receiver()
    {
        var received = new ConcurrentQueue<string>();
        await using var receiver = await StartReceiver(received);

        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [MerlinOpsTelemetry.OtlpEndpointKey] = receiver.Url,
            ["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf",
        });
        Assert.True(MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured(builder));

        await using var app = builder.Build();
        var tracer = app.Services.GetRequiredService<TracerProvider>();
        using (MerlinOpsTelemetry.WorkflowSource.StartActivity("otlp-test-workflow")) { }
        using (MerlinOpsTelemetry.Source.StartActivity("otlp-test-mission")) { }
        // The OTLP payload is protobuf; span names travel as UTF-8 strings inside it.
        bool Got(string name) => received.Any(body => body.Contains(name));
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!(Got("otlp-test-workflow") && Got("otlp-test-mission")) && DateTime.UtcNow < deadline)
        {
            tracer.ForceFlush(5_000);
            await Task.Delay(100);
        }

        Assert.True(Got("otlp-test-workflow"), "MAF workflow span did not reach the loopback receiver.");
        Assert.True(Got("otlp-test-mission"), "Mission span did not reach the loopback receiver.");
    }

    private static async Task<Receiver> StartReceiver(ConcurrentQueue<string> received)
    {
        var builder = WebApplication.CreateSlimBuilder();
        // The test output folder carries the API's appsettings.json (AllowedHosts=localhost); the receiver is addressed by IP.
        builder.Configuration["AllowedHosts"] = "*";
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.MapPost("/v1/traces", async (HttpRequest request) =>
        {
            using var buffer = new MemoryStream();
            await request.Body.CopyToAsync(buffer);
            received.Enqueue(System.Text.Encoding.UTF8.GetString(buffer.ToArray()));
            return Results.Ok();
        });
        app.MapPost("/v1/metrics", () => Results.Ok());
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return new Receiver(app, address);
    }

    private sealed record Receiver(WebApplication App, string Url) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => App.DisposeAsync();
    }
}
