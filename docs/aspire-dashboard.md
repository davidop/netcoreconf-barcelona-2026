# Local Aspire dashboard

The Aspire AppHost starts the MerlinOps API and the Aspire dashboard on the presenter's laptop. The API sends its own OpenTelemetry traces and metrics to the dashboard over loopback OTLP. Nothing is provisioned in Azure and nothing leaves the machine.

Status: **local; scheduled in act 1, minute 19–20 (slide #12), not rehearsed yet.** After Érika runs v1 vs v2, David opens this trace for 45–60 s; the AppHost replaces terminal A. Stage steps in the [runbook](demo-runbook.md#dashboard-de-aspire-en-local-acto-1-minuto-1920).

## Run it

```powershell
dotnet run --project src/MerlinOps.AppHost
```

- Dashboard: `https://localhost:17080`. The console prints a one-time login URL with a token; open that one.
- API: `http://localhost:5080`, the same address Slidev and `tools/conference-preflight.ps1 -ExerciseLocal` use. Do not also start `dotnet run --project src/MerlinOps.Api`: both bind 5080.
- The API endpoint is not proxied (`IsProxied = false`). Before this change the Aspire proxy took 5080, the API failed to bind, and the AppHost started a dashboard with no running API.

## What appears

Checked on 2026-12-10 against a local run (Aspire.AppHost.Sdk 13.6.5, OpenTelemetry 1.18.0):

| Request | Trace in the dashboard |
| --- | --- |
| `POST /api/incident/compare` (Slidev `IncidentImprovement.vue`) | 31 spans: the request, then `invoke_workflow incident-guardians-v1` and `incident-guardians-v2`, each with `executor.process` for IncidentPlanner, FinOpsGuardian, GovernanceGuardian, QualityGuardian and TelemetryGuardian |
| `POST /api/runs/maf-stream` (Slidev `MissionControl.vue`) | 16 spans for the MAF Guardian workflow |
| `POST /api/erika/compare` | Request span only (that engine has no workflow spans) |

Executor spans carry `executor.id`, `executor.type` and `message.type` only. MAF does not emit executor input or output. The `MerlinOps.Delegation` and `MerlinOps.Foundry` meters are wired for OTLP as well, but their counters only move on delegated missions, which are off locally; metrics were not checked in the dashboard.

**How to read it honestly:**

- The data is synthetic (`SYNTHETIC_FIXTURE`, mode `SIMULATED`). The spans are real telemetry of a local, deterministic run, not of Copilot Studio or the hosted API.
- **Do not compare v1 and v2 durations.** v1 runs first and pays JIT and workflow build (about 89 ms against 2 ms in the check above). That is warm-up, not an improvement.
- The "9 → 4 calls" of the comparison are local tool adapter calls. They are not spans; the trace shows the Guardian graph running twice.
- The dashboard header shows a **"Live run"** chip. It means the AppHost is running. It is not the talk's LIVE mode.
- Act 2 missions run in the hosted API and go to Application Insights only. This dashboard never sees them.

## Guards

- **Loopback only.** `MerlinOpsTelemetry.AddLocalOtlpExportIfConfigured` wires OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is an http(s) URI on localhost or a loopback IP, and every signal-specific endpoint set (`OTEL_EXPORTER_OTLP_TRACES_ENDPOINT`, `OTEL_EXPORTER_OTLP_METRICS_ENDPOINT`) is loopback too. Anything else is ignored (fail-closed), so a collector configured in Azure Container Apps never receives telemetry through this path without a review. Tests: `LocalDashboardTelemetryTests`.
- **No logs.** Only traces and metrics are exported; console output still shows in the dashboard's Console tab.
- **Same sources as Application Insights.** `MerlinOps.Delegation`, `MerlinOps.Foundry`, `MerlinOps.Workflows`, plus ASP.NET Core request spans (without `/health`) when Application Insights is not configured. With a connection string the Azure Monitor distro already instruments requests.
- **Aspire's development defaults reverted.** Aspire sets `OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT=true` and disables URL query redaction. The AppHost sets all three back to `false`; the Foundry explainer also forces `EnableSensitiveData = false` in code. Verified in the dashboard's resource view on 2026-12-10.

## Before projecting it

- Open the login URL before going on stage; the token is in the console and in the browser's address bar.
- Dismiss the "Aspire 17.0.1 is available" banner.
- Do not open the resource details pane: it shows the local project path, including the user profile folder. Environment values are masked by default; do not reveal them.
- Keep the Traces view and one trace's waterfall. Fallback screenshot: [`slides/public/captures/aspire-trace.png`](../slides/public/captures/aspire-trace.png), taken on 2026-12-10 after a warm-up. In it v1 takes 0.66 ms and v2 0.93 ms, which is one more reason not to read durations as an improvement.

[← Back to status](status.md)
