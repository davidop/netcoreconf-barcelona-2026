// Local Aspire orchestration only. No Azure resources are provisioned.
// The dashboard receives the API's OpenTelemetry over loopback OTLP (docs/aspire-dashboard.md).
var builder = DistributedApplication.CreateBuilder(args);

// Not proxied: the API itself listens on http://localhost:5080, the address Slidev and the runbook use.
// With the default proxy, Aspire's proxy takes 5080 and the API cannot bind it.
// Aspire's development defaults turn on GenAI message capture and turn off URL query redaction.
// MerlinOps keeps prompts, model text and query strings out of telemetry (docs/security.md), so both are reverted here;
// the Foundry explainer also sets EnableSensitiveData = false in code.
var api = builder.AddProject<Projects.MerlinOps_Api>("merlinops-api")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithEnvironment("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT", "false")
    .WithEnvironment("OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION", "false")
    .WithEnvironment("OTEL_DOTNET_EXPERIMENTAL_HTTPCLIENT_DISABLE_URL_QUERY_REDACTION", "false");

var repoRoot = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", ".."));

// The Slidev deck: `npm run dev` in slides/ (slidev --port 3030). Not proxied, so the deck keeps http://localhost:3030.
// A plain executable, not AddJavaScriptApp: in Aspire 13.6.5, AddJavaScriptApp(...).WithNpm(install: false) still
// produced a "slides-installer" resource in a model test. An `npm install` needs the network and can rewrite
// package-lock.json. Dependencies come from `npm ci` in the runbook.
// The deck does not wait for the API (Replay works without it) and exports no telemetry:
// it only appears here for its state and console output.
builder.AddExecutable("slides", "npm", Path.Combine(repoRoot, "slides"), "run", "dev")
    .WithHttpEndpoint(port: 3030, isProxied: false);

// Conference preflight with -ExerciseLocal: three synthetic cases against localhost:5080 only.
// Explicit start, so it only runs when the presenter presses ▶ in the dashboard; it waits for the API.
// Windows PowerShell 5.1 ships with Windows; the execution policy is set for this process only
// (a Group Policy setting still takes precedence).
string[] preflightArgs = ["-NoProfile", "-NonInteractive", "-File", Path.Combine("tools", "conference-preflight.ps1"), "-ExerciseLocal"];
var preflight = OperatingSystem.IsWindows()
    ? builder.AddExecutable("preflight", "powershell", repoRoot, ["-ExecutionPolicy", "RemoteSigned", .. preflightArgs])
    : builder.AddExecutable("preflight", "pwsh", repoRoot, preflightArgs);
preflight
    .WithExplicitStart()
    .WaitFor(api)
    .WithParentRelationship(api);

builder.Build().Run();
