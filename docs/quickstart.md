# Quickstart — safe local conference demo

[← Back to README](../README.md) · [Conference Mode](conference-mode.md) · [Presenter runbook](demo-runbook.md) · [Architecture](architecture.md)

> **Zero Azure credentials. Zero cloud resources.** Everything in this guide is either a local deterministic Microsoft Agent Framework workflow or a synthetic Replay fixture.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22+](https://nodejs.org/) with npm
- Git
- Optional: a recent desktop browser with WebGL for procedural MerlinOps 3D. A static SVG fallback is provided for reduced-motion users and unsupported environments.

No Docker, Azure subscription, Entra tenant, Copilot Studio environment, Foundry deployment, or Terraform is required for the local demo.

**Alternative: dev container.** Instead of installing the prerequisites, open the repository in [GitHub Codespaces](https://codespaces.new/davidop/netcoreconf-barcelona-2026?quickstart=1) or in VS Code with the Dev Containers extension and Docker. [`.devcontainer/`](../.devcontainer/devcontainer.json) installs the same versions as CI (.NET 10, Node.js 22, Playwright Chromium, Python 3.12 with APM, PowerShell 7, Terraform 1.10.5, Azure CLI) and restores dependencies, so you can skip to step 2. Ports 5080 and 3030 keep their numbers on your machine, which the API's local CORS rule needs. The container is for development and tests; present from the rehearsed host setup.

## 1. Get the sample

~~~bash
git clone https://github.com/davidop/netcoreconf-barcelona-2026.git
cd netcoreconf-barcelona-2026
dotnet --version
node --version
~~~

## 2. Run the local API

~~~bash
dotnet run --project src/MerlinOps.Api
~~~

The API listens at **http://localhost:5080** by default. Health returns SIMULATED and cloudWritesEnabled=false.

~~~bash
curl http://localhost:5080/health
curl http://localhost:5080/api/scenarios
~~~

## 3. Start the interactive presentation

In another terminal:

~~~bash
cd slides
npm ci
npm run dev
~~~

Open the address Slidev prints (normally **http://localhost:3030**), then navigate to **slide 11: Mission Control (Replay)**; el comparador de mejora local real MAF está en **slide 12**.

- **REPLAY**: click Reproducir; no backend required.
- **SIMULATED SSE**: with API running on localhost, choose the button to run the real Microsoft Agent Framework fan-out with deterministic Guardian results.
- **LIVE**: unavailable by design. The publicly hosted GitHub Pages site cannot call the local API.

## 4. Run the scenario API directly

~~~bash
curl -X POST http://localhost:5080/api/runs/maf-simulate \
  -H "Content-Type: application/json" \
  -d '{"scenario":"finops-success"}'
~~~

Replace the scenario identifier with **policy-block** or **quality-rollback**. The response contains a run ID, mode SIMULATED and ordered events. To replay it, call **GET /api/runs/{id}/events** or **GET /api/runs/{id}/stream** (Server-Sent Events).

To subscribe while the run is still executing (what Mission Control does), start it with **POST /api/runs/maf-stream** instead: it returns `202 Accepted` with the run ID and `status: RUNNING`, and **GET /api/runs/{id}/stream** delivers each event with `id:` = sequence. Send `Last-Event-ID: <n>` to resume after event *n*. The 300 ms gap between events is presentational pacing (`MerlinOps:StreamPacingMs`), not workflow latency.

On Windows PowerShell, use **Invoke-RestMethod**:

~~~powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/runs/maf-simulate" -Method Post -ContentType "application/json" -Body '{"scenario":"policy-block"}'
~~~

## Conference preflight local, sin cloud

Desde la raíz del repo, comprueba los assets sin arrancar nada:

~~~powershell
./tools/conference-preflight.ps1
~~~

Con la API local ya arrancada en otra terminal, ejecuta las tres misiones sintéticas:

~~~powershell
./tools/conference-preflight.ps1 -ExerciseLocal
~~~

Érika describe el resultado esperado desde la experiencia Copilot y lanza cada caso; David prepara el entorno y valida MAF. **Esto no prueba una conexión cloud**. Para preparar el guion, los cuatro modos de escenario y los ensayos, sigue [Conference Mode](conference-mode.md).

## 5. Verify safety and behavior

~~~bash
dotnet test tests/MerlinOps.Tests/MerlinOps.Tests.csproj
python3 -m unittest discover -s tools/tests -v
cd slides
npm test
npm run build
~~~

Browser E2E (requires Playwright Chromium):

~~~bash
cd slides
npx playwright install chromium
npx playwright test
~~~

The suite builds the deck and serves it on port 3030. If that port is taken, for example by another worktree running its own E2E, set `PW_PORT`: `PW_PORT=3032 npx playwright test` (PowerShell: `$env:PW_PORT=3032; npx playwright test`). Outside CI, Playwright reuses a server already listening on the port, so a server from another worktree would test the wrong code.

The automated CI jobs are [MerlinOps CI](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml) and [Slidev Browser E2E](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml).

## Troubleshooting

| Symptom | Check |
|---|---|
| SSE button disabled on public Pages | Expected: only localhost can call the local API |
| SSE fails locally | API must be running on port 5080; localhost CORS is limited to the Slidev dev origin |
| Blank WebGL visual | Enable hardware acceleration or rely on static fallback / prefers-reduced-motion |
| SDK restore or build fails | Confirm .NET 10 SDK and resolved NuGet feeds; inspect CI for pinned package compatibility |
| Can't install Node modules | Use supported Node LTS and npm; check network/npm registry; a lock file is now committed, so prefer npm ci |

## Security boundary

This developer API is **not a hardened public service**. Keep it bound to local development and never expose real tenant credentials or add cloud write actions without implementing Entra authentication, RBAC, verified approval and separately authorizing Azure provisioning.
