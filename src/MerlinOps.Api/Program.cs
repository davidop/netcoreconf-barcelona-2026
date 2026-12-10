using System.Text.Json;
using MerlinOps.Api;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("MERLINOPS_URL") ?? "http://localhost:5080");
builder.Services.AddSingleton(new PolicyEngine(Path.Combine(AppContext.BaseDirectory, "guardrails.yaml")));
builder.Services.AddSingleton<SimulationEngine>();
builder.Services.AddSingleton<MafSimulationEngine>();
builder.Services.AddSingleton<ErikaOptimizationEngine>();
builder.Services.AddSingleton<IncidentImprovementEngine>();
builder.Services.AddSingleton<LiveRunFeed>();
builder.Services.AddSingleton(new SqliteRunStore(
    Environment.GetEnvironmentVariable("MERLINOPS_DB")
    ?? Path.Combine(AppContext.BaseDirectory, "merlinops.db")));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

// Application Insights export only when APPLICATIONINSIGHTS_CONNECTION_STRING is set (never committed).
MerlinOpsTelemetry.AddAzureMonitorIfConfigured(builder);
// Local Aspire dashboard (docs/aspire-dashboard.md): OTLP only to a loopback endpoint the AppHost sets; remote endpoints are ignored.
MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured(builder);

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
    // Verified human review of PASS missions: a MAF workflow paused at a RequestPort; it deploys nothing.
    builder.Services.AddSingleton<IMissionReviewWorkflow, MafMissionReviewWorkflow>();
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddSingleton<CopilotDelegationService>();
    builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, DelegationCallerHandler>();
    builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, DelegationReviewerHandler>();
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
        .AddPolicy("CopilotDelegationReader", policy => policy.RequireAuthenticatedUser())
        .AddPolicy("CopilotDelegationReviewer", policy => policy.RequireAuthenticatedUser().AddRequirements(new DelegationReviewerRequirement()));
}

if (delegation.A2AEnabled)
{
    if (!delegation.Enabled)
        throw new InvalidOperationException($"{CopilotDelegationOptions.Section}:A2AEnabled requires {CopilotDelegationOptions.Section}:Enabled.");
    var urlError = CopilotA2A.ValidatePublicBaseUrl(delegation.A2APublicBaseUrl);
    if (urlError is not null)
        throw new InvalidOperationException($"{CopilotDelegationOptions.Section}:A2APublicBaseUrl {urlError}");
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
        var (body, rejection) = await ReadBoundedJsonAsync(request, ct);
        if (rejection is not null) return rejection;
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

    // Missions awaiting a verified human review. Reviewer policy: scope + operator role.
    app.MapGet("/api/integrations/copilot/missions/pending-review", (HttpContext context, CopilotDelegationService service) =>
        Results.Json(service.ListPendingReviews(DelegationClaims.Actor(context.User)!), DelegationContract.ResponseJson))
        .RequireAuthorization("CopilotDelegationReviewer");

    // A review is counted only here, after the token checks; chat text never approves. It deploys nothing.
    // The reviewer's object ID and the reviewId are never logged or echoed.
    app.MapPost("/api/integrations/copilot/mission/{missionId}/review", async (string missionId, HttpRequest request,
        CopilotDelegationService service, CancellationToken ct) =>
    {
        var (body, rejection) = await ReadBoundedJsonAsync(request, ct);
        if (rejection is not null) return rejection;
        if (!ReviewContract.TryParse(body, out var review, out var error))
            return Results.BadRequest(new { error });

        ReviewResult result;
        try
        {
            result = await service.ReviewAsync(missionId, DelegationClaims.Actor(request.HttpContext.User)!, review.Decision, review.ReviewId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            // The service already failed closed; never leak exception detail to the caller.
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }
        return result.Kind switch
        {
            ReviewResultKind.Reviewed or ReviewResultKind.Replayed => Results.Json(result.View, DelegationContract.ResponseJson),
            ReviewResultKind.NotFound => Results.NotFound(),
            ReviewResultKind.SelfReview => Results.Json(new { error = "SELF_REVIEW_FORBIDDEN" }, statusCode: StatusCodes.Status403Forbidden),
            ReviewResultKind.NotAwaiting => Results.Conflict(new { error = "NOT_AWAITING_REVIEW" }),
            ReviewResultKind.Expired => Results.Conflict(new { error = "REVIEW_EXPIRED" }),
            _ => Results.Conflict(new { error = "ALREADY_REVIEWED" }),
        };
    }).RequireAuthorization("CopilotDelegationReviewer");

    // Bounded read: also covers chunked requests that declare no Content-Length.
    static async Task<(JsonElement Body, IResult? Rejection)> ReadBoundedJsonAsync(HttpRequest request, CancellationToken ct)
    {
        var buffer = new byte[DelegationContract.MaxBodyBytes + 1];
        int total = 0, read;
        while ((read = await request.Body.ReadAsync(buffer.AsMemory(total), ct)) > 0)
        {
            total += read;
            if (total > DelegationContract.MaxBodyBytes) return (default, Results.BadRequest(new { error = "BODY_TOO_LARGE" }));
        }
        try { return (JsonDocument.Parse(buffer.AsMemory(0, total)).RootElement, null); }
        catch (JsonException) { return (default, Results.BadRequest(new { error = "INVALID_JSON" })); }
    }

    // A2A adapter over the same core (docs/copilot-studio-compatibility.md, row 2); same caller policy as the REST route.
    if (delegation.A2AEnabled) app.MapCopilotA2A(delegation);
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
// Starts a local MAF run and returns at once, so Mission Control subscribes while the workflow runs.
// Events are published as MAF raises them; they remain SIMULATED and SYNTHETIC.
app.MapPost("/api/runs/maf-stream", (StartRun request, LiveRunFeed feed) =>
{
    if (request.Scenario is null || !SimulationEngine.Scenarios.Any(s => s.Id == request.Scenario))
        return Results.BadRequest(new { error = "Unknown scenario" });
    var live = feed.Start(request.Scenario);
    if (live is null)
        return Results.Json(new { error = "TOO_MANY_RUNS_IN_FLIGHT" }, statusCode: StatusCodes.Status429TooManyRequests);
    return Results.Accepted($"/api/runs/{live.Id}/stream", new { live.Id, live.Scenario, live.Mode, status = live.Status });
});

// SSE: in-flight runs from the live feed, finished runs from SQLite. id = event sequence, so a reconnecting
// EventSource (Last-Event-ID) resumes without repeating events. Pacing is presentational, not workflow latency.
var streamPacing = TimeSpan.FromMilliseconds(Math.Max(0, builder.Configuration.GetValue("MerlinOps:StreamPacingMs", 300)));
app.MapGet("/api/runs/{id}/stream", async (string id, HttpContext context, LiveRunFeed feed, SqliteRunStore store) =>
{
    var ct = context.RequestAborted;
    var after = MissionStream.ParseLastEventId(context.Request.Headers["Last-Event-ID"]);
    IAsyncEnumerable<MissionEvent> events;
    string mode;
    if (feed.Find(id) is { } live)
    {
        events = live.ReadAsync(after, ct);
        mode = live.Mode;
    }
    else
    {
        var run = await store.GetAsync(id, ct);
        if (run is null) return Results.NotFound();
        events = MissionStream.After(run.Events, after);
        mode = run.Mode;
    }
    context.Response.Headers["X-Accel-Buffering"] = "no";
    return TypedResults.ServerSentEvents(MissionStream.FramesAsync(mode, events, streamPacing, ct));
});

app.Run();

public sealed record StartRun(string? Scenario);
public sealed record ErikaCompareRequest(string? CaseId);
public sealed record IncidentCompareRequest(string? CaseId);
public partial class Program { }
