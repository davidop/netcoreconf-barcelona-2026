# Local Aspire dashboard

The Aspire AppHost starts the MerlinOps API, the Slidev deck and the Aspire dashboard on the presenter's laptop, and registers the conference preflight as a resource started by hand. The API sends its own OpenTelemetry traces and metrics to the dashboard over loopback OTLP. Nothing is provisioned in Azure and nothing leaves the machine.

Status: **local; scheduled in act 1, minute 19–20 (slide #12), not rehearsed yet.** After Érika runs v1 vs v2, David opens this trace for 45–60 s; the AppHost replaces terminals A (API), B (Slidev) and C (preflight, now ▶ in the dashboard). Starting Slidev and the preflight from the AppHost has not been rehearsed either. Stage steps in the [runbook](demo-runbook.md#dashboard-de-aspire-en-local-acto-1-minuto-1920).

## Run it

```powershell
cd slides; npm ci; cd ..   # once, or after package-lock.json changes
dotnet run --project src/MerlinOps.AppHost
```

- Dashboard: `https://localhost:17080`. The console prints a one-time login URL with a token; open that one.
- API: `http://localhost:5080`, the same address Slidev and `tools/conference-preflight.ps1 -ExerciseLocal` use. Do not also start `dotnet run --project src/MerlinOps.Api`: both bind 5080.
- The API endpoint is not proxied (`IsProxied = false`). Before this change the Aspire proxy took 5080, the API failed to bind, and the AppHost started a dashboard with no running API.
- Slides: `http://localhost:3030`, also not proxied. Do not also run `npm run dev`: both bind 3030.

## Resources

| Resource | What it runs | Starts | Telemetry |
| --- | --- | --- | --- |
| `merlinops-api` | `src/MerlinOps.Api` on `localhost:5080` | With the AppHost | Traces and metrics over loopback OTLP (below) |
| `slides` | `npm run dev` in `slides/` (`slidev --port 3030`) | With the AppHost; does not wait for the API, Replay works without it | None. State and console only |
| `preflight` | `tools/conference-preflight.ps1 -ExerciseLocal` from the repository root (on Windows, Windows PowerShell with execution policy `RemoteSigned` for that process only, which a Group Policy setting still overrides; `pwsh` elsewhere) | Only with ▶ in the dashboard, after the API is running; shown under `merlinops-api` | None of its own. Its three `POST /api/incident/compare` requests (and the `GET /api/integrations/preflight` check) appear as API traces; `/health` is filtered out |

- **No installer.** `slides` is a plain executable, not `AddJavaScriptApp`. In a model test with Aspire 13.6.5, `AddJavaScriptApp(...).WithNpm(install: false)` still produced a `slides-installer` resource, although the API docs say `install: false` should not create one. An installer would run `npm install`, which needs the network and can rewrite `package-lock.json`. Dependencies come from `npm ci` once.
- **The preflight only talks to `localhost:5080`** and runs the three synthetic cases. It does not query Azure, Foundry or Copilot Studio. The resource ends as *Finished* whether it passes or fails: check that the exit code is 0 and that the console ends with `[PASS] Tres casos ejecutados…`. Otherwise the reason is in its console.
- Aspire also adds a hidden `merlinops-api-rebuilder` helper; it is not a service.
- Checked on 2026-12-10 in one local run on Windows: `slides` and `merlinops-api` reached *Running* (`/health` and `localhost:3030` answered 200), `preflight` stayed *Not started* until ▶, then ran under Windows PowerShell, printed `[PASS]` for the three synthetic cases and ended *Finished*. Its three `POST /api/incident/compare` requests appeared in Traces, each with 31 spans. Not checked on macOS or Linux (`pwsh`), nor on the stage laptop.
- Model tests: `tests/MerlinOps.AppHost.Tests` builds the AppHost model without starting anything and checks ports, proxies, privacy variables, explicit start, the wait on the API and that no installer resource is added before the deck (`slides` runs `npm run dev` only).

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
- Do not open the resource details pane of any resource: it shows the local project path or the command line with the working folder, including the user profile folder. Environment values are masked by default; do not reveal them. The same applies to the console of `slides` and `preflight` if it prints paths.
- Keep the Traces view and one trace's waterfall. Fallback screenshot: [`slides/public/captures/aspire-trace.png`](../slides/public/captures/aspire-trace.png), taken on 2026-12-10 after a warm-up. In it v1 takes 0.66 ms and v2 0.93 ms, which is one more reason not to read durations as an improvement.

[← Back to status](status.md)
