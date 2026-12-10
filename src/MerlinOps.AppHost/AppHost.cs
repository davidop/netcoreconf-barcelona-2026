// Local Aspire orchestration only. No Azure resources are provisioned.
// The dashboard receives the API's OpenTelemetry over loopback OTLP (docs/aspire-dashboard.md).
var builder = DistributedApplication.CreateBuilder(args);

// Not proxied: the API itself listens on http://localhost:5080, the address Slidev and the runbook use.
// With the default proxy, Aspire's proxy takes 5080 and the API cannot bind it.
// Aspire's development defaults turn on GenAI message capture and turn off URL query redaction.
// MerlinOps keeps prompts, model text and query strings out of telemetry (docs/security.md), so both are reverted here;
// the Foundry explainer also sets EnableSensitiveData = false in code.
builder.AddProject<Projects.MerlinOps_Api>("merlinops-api")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "false")
    .WithEnvironment("OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION", "false")
    .WithEnvironment("OTEL_DOTNET_EXPERIMENTAL_HTTPCLIENT_DISABLE_URL_QUERY_REDACTION", "false");

builder.Build().Run();
