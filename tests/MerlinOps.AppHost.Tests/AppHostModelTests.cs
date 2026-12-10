using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MerlinOps.AppHost.Tests;

// Builds the AppHost model without starting it: no processes, no DCP, no network.
public sealed class AppHostModelTests
{
    private static async Task<DistributedApplicationModel> BuildModelAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.MerlinOps_AppHost>();
        var app = await builder.BuildAsync();
        return app.Services.GetRequiredService<DistributedApplicationModel>();
    }

    private static IResource Resource(DistributedApplicationModel model, string name) =>
        Assert.Single(model.Resources, r => r.Name == name);

    [Fact]
    public async Task Only_the_api_the_deck_and_the_preflight_are_orchestrated()
    {
        var model = await BuildModelAsync();
        // Aspire adds a hidden "<project>-rebuilder" helper for every project resource; it is not a service.
        var names = model.Resources.Select(r => r.Name).Where(n => !n.EndsWith("-rebuilder", StringComparison.Ordinal));
        Assert.Equal(["merlinops-api", "preflight", "slides"], names.Order().ToArray());
    }

    [Fact]
    public async Task Api_keeps_port_5080_unproxied_and_privacy_defaults()
    {
        var model = await BuildModelAsync();
        var api = Resource(model, "merlinops-api");

        var http = Assert.Single(api.Annotations.OfType<EndpointAnnotation>(), e => e.Name == "http");
        Assert.False(http.IsProxied);

        var env = await ((IResourceWithEnvironment)api).GetEnvironmentVariableValuesAsync(DistributedApplicationOperation.Run);
        Assert.Equal("false", env["OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT"]);
        Assert.Equal("false", env["OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION"]);
        Assert.Equal("false", env["OTEL_DOTNET_EXPERIMENTAL_HTTPCLIENT_DISABLE_URL_QUERY_REDACTION"]);
    }

    [Fact]
    public async Task Slides_run_npm_dev_on_3030_without_installer_or_api_dependency()
    {
        var model = await BuildModelAsync();
        var slides = Assert.IsType<ExecutableResource>(Resource(model, "slides"));

        Assert.Equal("slides", Path.GetFileName(slides.WorkingDirectory));
        Assert.Equal("npm", slides.Command);
        var args = await slides.GetArgumentValuesAsync();
        Assert.Equal(["run", "dev"], args);

        var http = Assert.Single(slides.Annotations.OfType<EndpointAnnotation>());
        Assert.Equal(3030, http.Port);
        Assert.False(http.IsProxied);

        // Starting the AppHost must not run npm install or rewrite package-lock.json: nothing runs before the deck.
        Assert.DoesNotContain(model.Resources, r => r.Name.StartsWith("slides-", StringComparison.Ordinal));
        Assert.True(File.Exists(Path.Combine(slides.WorkingDirectory, "package-lock.json")));
        // The deck works in Replay without the API, so it must not wait for it.
        Assert.Empty(slides.Annotations.OfType<WaitAnnotation>());
        // The deck is not wired to OTLP.
        Assert.Empty(slides.Annotations.OfType<OtlpExporterAnnotation>());
    }

    [Fact]
    public async Task Preflight_is_explicit_start_local_only_and_waits_for_the_api()
    {
        var model = await BuildModelAsync();
        var preflight = Assert.IsType<ExecutableResource>(Resource(model, "preflight"));

        Assert.Single(preflight.Annotations.OfType<ExplicitStartupAnnotation>());
        var wait = Assert.Single(preflight.Annotations.OfType<WaitAnnotation>());
        Assert.Equal("merlinops-api", wait.Resource.Name);

        Assert.True(File.Exists(Path.Combine(preflight.WorkingDirectory, "tools", "conference-preflight.ps1")));
        Assert.Contains(preflight.Command, new[] { "powershell", "pwsh" });

        var args = await preflight.GetArgumentValuesAsync();
        Assert.Equal("-ExerciseLocal", args[^1]);
        Assert.Equal(Path.Combine("tools", "conference-preflight.ps1"), args[^2]);
        Assert.DoesNotContain(args, a => a.Equals("Bypass", StringComparison.OrdinalIgnoreCase)
            || a.Equals("Unrestricted", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(preflight.Annotations.OfType<OtlpExporterAnnotation>());
    }
}
