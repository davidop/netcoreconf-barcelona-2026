using System.Text.Json;
using MerlinOps.Api;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("MERLINOPS_URL") ?? "http://localhost:5080");
builder.Services.AddSingleton(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml")));
builder.Services.AddSingleton<SimulationEngine>();
builder.Services.AddSingleton<MafSimulationEngine>();
builder.Services.AddSingleton<ErikaOptimizationEngine>();
builder.Services.AddSingleton<IncidentImprovementEngine>();
builder.Services.AddSingleton(new SqliteRunStore(
    Environment.GetEnvironmentVariable("MERLINOPS_DB")
    ?? Path.Combine(AppContext.BaseDirectory, "merlinops.db")));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

// Application Insights export only when APPLICATIONINSIGHTS_CONNECTION_STRING is set (never committed).
MerlinOpsTelemetry.AddAzureMonitorIfConfigured(builder);

// Copilot Studio delegation (docs/copilot-studio-integration-design.md): off unless configured.
var delegation = builder.Configuration.GetSection(CopilotDelegationOptions.Section).Get<CopilotDelegationOptions>() ?? new();

// Foundry explainer (docs/foundry-adapter.md): off unless configured; only used by delegated missions.
var foundry = builder.Configuration.GetSection(FoundryOptions.Section).Get<FoundryOptions>() ?? new();
if (foundry.Enabled)
{
    if (!delegation.Enabled)
        throw new InvalidOperationException($"{FoundryOptions.Section}:Enabled requires {CopilotDelegationOptions.Section}:Enabled (Foundry only explains delegated missions).");
    var foundryErrors = FoundryOptions.Validate(foundry);
    if (foundryErrors.Count > 0)
        throw new InvalidOperationException($"{FoundryOptions.Section}: " + string.Join(" ", foundryErrors));
}
if (delegation.Enabled)
{
    if (string.IsNullOrWhiteSpace(delegation.Authority) || string.IsNullOrWhiteSpace(delegation.Audience))
        throw new InvalidOperationException(
            $"{CopilotDelegationOptions.Section}:Enabled requires Authority and Audience (tenant-specific Entra settings, never committed).");

    builder.Services.Configure<CopilotDelegationOptions>(builder.Configuration.GetSection(CopilotDelegationOptions.Section));
    builder.Services.AddSingleton<LocalIncidentEvaluator>();
    if (foundry.Enabled)
    {
        // The real client is built lazily, on first mission, so startup never contacts Azure.
        builder.Services.AddSingleton<IModelExplainer>(sp => new FoundryModelExplainer(
            foundry, FoundryChatClients.Create(foundry), sp.GetRequiredService<ILogger<FoundryModelExplainer>>()));
        builder.Services.AddSingleton<IIncidentEvaluator, FoundryIncidentEvaluator>();
    }
    else
        builder.Services.AddSingleton<IIncidentEvaluator>(sp => sp.GetRequiredService<LocalIncidentEvaluator>());
    builder.Services.AddSingleton<CopilotDelegationService>();
    builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, DelegationCallerHandler>();
    builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            // Signature, lifetime, issuer (tenant) and audience are validated by the handler.
            options.Authority = delegation.Authority;
            options.Audience = delegation.Audience;
            options.MapInboundClaims = false;
        });
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("CopilotDelegationCaller", policy => policy.RequireAuthenticatedUser().AddRequirements(new DelegationCallerRequirement()))
        .AddPolicy("CopilotDelegationReader", policy => policy.RequireAuthenticatedUser());
}

// Public hosting (Azure Container Apps) exposes only health + the Entra-protected delegation routes.
// The developer endpoints below stay local: they are unauthenticated by design.
var delegationOnlySurface = string.Equals(
    builder.Configuration["MerlinOps:PublicSurface"], "DelegationOnly", StringComparison.OrdinalIgnoreCase);
if (delegationOnlySurface && !delegation.Enabled)
    throw new InvalidOperationException("MerlinOps:PublicSurface=DelegationOnly requires MerlinOps:CopilotDelegation:Enabled.");

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options => options.AddPolicy("LocalSlidev", policy =>
        policy.WithOrigins("http://localhost:3030", "http://127.0.0.1:3030")
            .WithMethods("GET", "POST")
            .WithHeaders("Content-Type")));
}

var app = builder.Build();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
if (delegationOnlySurface)
{
    app.Use(async (ctx, next) =>
    {
        var path = ctx.Request.Path;
        if (path.Equals("/health", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/api/integrations/copilot", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
    });
}
if (app.Environment.IsDevelopment()) app.UseCors("LocalSlidev");
if (delegation.Enabled)
{
    app.UseAuthentication();
    app.UseAuthorization();

    // REST fallback of contracts/copilot-delegation.openapi.yaml. Acknowledges a mission; never a result or an approval.
    app.MapPost("/api/integrations/copilot/mission", async (HttpRequest request, CopilotDelegationService service, CancellationToken ct) =>
    {
        // Bounded read: also covers chunked requests that declare no Content-Length.
        var buffer = new byte[DelegationContract.MaxBodyBytes + 1];
        int total = 0, read;
        while ((read = await request.Body.ReadAsync(buffer.AsMemory(total), ct)) > 0)
        {
            total += read;
            if (total > DelegationContract.MaxBodyBytes) return Results.BadRequest(new { error = "BODY_TOO_LARGE" });
        }
        JsonElement body;
        try { body = JsonDocument.Parse(buffer.AsMemory(0, total)).RootElement; }
        catch (JsonException) { return Results.BadRequest(new { error = "INVALID_JSON" }); }
        if (!DelegationContract.TryParse(body, out var parsed, out var error))
            return Results.BadRequest(new { error });

        var actor = DelegationClaims.Actor(request.HttpContext.User)!;
        var result = service.Submit(actor, parsed!);
        return result.Kind switch
        {
            DelegationResultKind.Accepted or DelegationResultKind.Replayed => Results.Accepted(value: result.Receipt),
            DelegationResultKind.Conflict => Results.Conflict(new { error = "CORRELATION_ID_REUSED_WITH_DIFFERENT_PAYLOAD" }),
            _ => Results.Json(new { error = "MISSION_IN_PROGRESS" }, statusCode: StatusCodes.Status429TooManyRequests),
        };
    }).RequireAuthorization("CopilotDelegationCaller");

    // Private console lookup for the mission owner or the operator role (David's console).
    app.MapGet("/api/integrations/copilot/mission/{missionId}", (string missionId, HttpContext context, CopilotDelegationService service,
        Microsoft.Extensions.Options.IOptions<CopilotDelegationOptions> options) =>
    {
        var user = context.User;
        var isOperator = DelegationClaims.HasRole(user, options.Value.OperatorRole);
        if (!isOperator && !DelegationClaims.HasScope(user, options.Value.RequiredScope)) return Results.Forbid();
        var view = service.Find(missionId, DelegationClaims.Actor(user) ?? "", isOperator);
        return view is null ? Results.NotFound() : Results.Json(view, DelegationContract.ResponseJson);
    }).RequireAuthorization("CopilotDelegationReader");
}

app.MapGet("/health", () => Results.Ok(new
{
    ok = true, runtime = "SIMULATED", cloudWritesEnabled = false,
    integrations = "NOT_CONNECTED"
}));
app.MapGet("/api/config", () => Results.Ok(new
{
    mode = "SIMULATED", liveEnabled = false, cloudWritesEnabled = false,
    dataProvenance = "SYNTHETIC", requiresExternalApproval = true
}));
app.MapGet("/api/scenarios", () => Results.Ok(SimulationEngine.Scenarios));
// Safe readiness is metadata only: even a valid URL does NOT mean model/auth connectivity.
app.MapGet("/api/integrations/preflight", () => Results.Ok(MerlinOpsIntegrationPreflight.InspectEnvironment()));

// Erika's first slice: backend-enforced, entirely local comparisons over synthetic evidence.
// No authorized real Azure access, publication or Teams approval is implied.
app.MapGet("/api/erika/cases", () => Results.Ok(ErikaOptimizationEngine.Cases));
app.MapPost("/api/erika/compare", (ErikaCompareRequest request, ErikaOptimizationEngine engine) =>
{
    if (string.IsNullOrWhiteSpace(request.CaseId) ||
        !ErikaOptimizationEngine.Cases.Contains(request.CaseId, StringComparer.Ordinal))
        return Results.BadRequest(new { error = "Unknown test case" });
    return Results.Ok(engine.Compare(request.CaseId));
});

// Main 2026 conference story: local MAF execution on synthetic incident evidence.
// This is a developer-only comparison API, NOT a Copilot Studio public endpoint.
// It cannot approve operations, expose Foundry credentials or modify Azure.
app.MapGet("/api/incident/cases", () => Results.Ok(IncidentImprovementEngine.Cases));
app.MapPost("/api/incident/compare", async (
    IncidentCompareRequest request, IncidentImprovementEngine engine, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.CaseId) ||
        !IncidentImprovementEngine.Cases.Contains(request.CaseId, StringComparer.Ordinal))
        return Results.BadRequest(new { error = "Unknown incident scenario" });
    return Results.Ok(await engine.CompareAsync(request.CaseId, cancellationToken: ct));
});

app.MapPost("/api/runs/simulate", async (StartRun request, SimulationEngine engine, SqliteRunStore store, CancellationToken ct) =>
{
    if (request.Scenario is null || !SimulationEngine.Scenarios.Any(s => s.Id == request.Scenario))
        return Results.BadRequest(new { error = "Unknown scenario" });
    var run = engine.Execute(request.Scenario);
    await store.SaveAsync(run, ct);
    return Results.Created($"/api/runs/{run.Id}", run);
});

// Microsoft Agent Framework is executed locally; all executors return SYNTHETIC data.
app.MapPost("/api/runs/maf-simulate", async (StartRun request, MafSimulationEngine engine, SqliteRunStore store, CancellationToken ct) =>
{
    if (request.Scenario is null || !SimulationEngine.Scenarios.Any(s => s.Id == request.Scenario))
        return Results.BadRequest(new { error = "Unknown scenario" });
    var run = await engine.ExecuteAsync(request.Scenario);
    await store.SaveAsync(run, ct);
    return Results.Created($"/api/runs/{run.Id}", run);
});

app.MapGet("/api/runs/{id}", async (string id, SqliteRunStore store, CancellationToken ct) =>
{
    var run = await store.GetAsync(id, ct);
    return run is null ? Results.NotFound() : Results.Ok(run);
});
app.MapGet("/api/runs/{id}/events", async (string id, SqliteRunStore store, CancellationToken ct) =>
{
    var run = await store.GetAsync(id, ct);
    return run is null ? Results.NotFound() : Results.Ok(new { run.Mode, run.Scenario, run.Events });
});
app.MapGet("/api/runs/{id}/stream", async (string id, SqliteRunStore store, HttpContext context) =>
{
    var run = await store.GetAsync(id, context.RequestAborted);
    if (run is null)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/event-stream";
    context.Response.Headers["X-Accel-Buffering"] = "no";
    foreach (var missionEvent in run.Events)
    {
        var payload = JsonSerializer.Serialize(new { mode = run.Mode, missionEvent },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await context.Response.WriteAsync($"event: mission\ndata: {payload}\n\n", context.RequestAborted);
        await context.Response.Body.FlushAsync(context.RequestAborted);
        await Task.Delay(300, context.RequestAborted);
    }
    await context.Response.WriteAsync("event: complete\ndata: {}\n\n", context.RequestAborted);
});

app.Run();

public sealed record StartRun(string? Scenario);
public sealed record ErikaCompareRequest(string? CaseId);
public sealed record IncidentCompareRequest(string? CaseId);
public partial class Program { }
