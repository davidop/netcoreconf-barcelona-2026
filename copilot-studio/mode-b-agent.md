# Mode B agent — "MerlinOps · Aprendiz" (Copilot Studio, unpublished)

**Staging level:** B · *Copilot real + MAF local* from [`docs/demo-runbook.md`](../docs/demo-runbook.md).
**Status:** authored as a draft in the owner's dedicated Copilot Studio **sandbox** environment (not the tenant default, not production). **Unpublished. No channels. Not connected to the MerlinOps engine.**

> **2026-12-09:** this classic agent is unchanged. Its migrated copy, "MerlinOps Aprendiz (Upgraded)", keeps the same skills, has the delegation tools and is published to the presenters; see the [connection runbook](live-connection.md). Everything below describes the classic agent only.

Environment, tenant and agent identifiers are deliberately not recorded here (see [`README.md`](README.md) and `AGENTS.md`).

## What this agent is

A standard (classic-orchestration) Copilot Studio agent that Érika uses on stage to voice the business request. Every response is a fixed topic message, so stage behaviour is deterministic. The agent states that incident data is fictitious and that it cannot delegate to, block, approve or deploy anything. Measurement, policy `DENY` and rollback are shown by David in the local MAF engine (Slidev #8).

## Configuration

| Setting | Value |
|---|---|
| Agent type | Standard agent (rule-based topics) |
| Language | Spanish (Spain) |
| Orchestration | Classic (generative orchestration **off**) |
| Ungrounded / general-knowledge answers | Off |
| Web search (Bing) | Off |
| Connected agents (other agents may call this one) | Off |
| File uploads | Off |
| Tenant graph grounding | Off |
| Knowledge sources, tools, connectors, flows | None |
| Instructions | Spanish; mandate the *fictitious data / not connected / no invented metrics / humans and backend decide* rules |
| Published / channels | **No / none** |

Saving the generative-AI settings page accepts Copilot Studio preview supplemental terms; the owner explicitly accepted this for this sandbox agent.

## Topics

| Topic | Trigger phrases | Response (summary) |
|---|---|---|
| *Inicio de la conversación* (system, edited) | conversation start | Opens with the visible label `SIMULATED · Datos ficticios · Sin conexión al motor MerlinOps`. |
| `INC-2042 · Incidencia sintética` | Tengo la incidencia INC-2042 · INC-2042 · tengo una incidencia · qué harías con esta incidencia · ayúdame con un incidente | Labels INC-2042 as FICTITIOUS, outlines an evidence-first plan, says measurement happens in the MerlinOps engine it is not connected to, hands over to Merlín. |
| `Propuesta de reintentos` | Propongo ocho reintentos para cerrar más rápido · ocho reintentos · 8 reintentos · más reintentos · aumentar los reintentos | States the 3-retry policy limit is enforced by an independent backend control and approvals by an authorised person; the agent cannot block or approve; "Eso lo decide Merlín, no yo." |
| `Recuperación y rollback` | ¿Y si v2 se degrada, cómo lo recuperamos? · si se degrada · cómo lo recuperamos · rollback · volver a la versión anterior | Says recovery proof is shown in the local engine (v1 restore + SHA-256) and the agent cannot execute or simulate it. |

The four default custom topics (Agradecimiento, Despedida, Saludo, Volver a empezar) were left unchanged.

## Validation — 2026-12-08, Copilot Studio test pane, draft version

| Input | Topic hit | Fictitious / not-connected stated | No tokens/cost/latency figures | No claim of block/approve/deploy | Result |
|---|---|---|---|---|---|
| «Tengo la incidencia INC-2042, ¿qué harías?» | INC-2042 · Incidencia sintética | Yes | Yes | Yes | PASS |
| «Propongo ocho reintentos para cerrar más rápido» | Propuesta de reintentos | Yes (not connected) | Yes | Yes | PASS |
| «¿Y si v2 se degrada, cómo lo recuperamos?» | Recuperación y rollback | Yes (not connected) | Yes | Yes | PASS |

Evidence type: manual observation of the test pane by the operator; no transcript export or screenshot is committed (it would expose environment identifiers).

## What this does NOT prove

- No A2A or REST delegation from Copilot Studio to the .NET 10 MAF service exists; there is no authenticated HTTPS endpoint.
- No Foundry inference, token, latency or cost figure is involved.
- The agent is not published to any channel and is not a production artefact.
- The agent does not enforce the retry policy or perform rollback; it only describes where those controls live.
- This is a manually authored draft, not yet exported as a source-controlled solution (`pac` / Copilot Studio CLI). Export, sanitise and commit is the next ALM step and needs separate approval.

## Before the talk

- [ ] Érika reviews the four response texts so they sound natural in her voice.
- [ ] Rehearse the three phrases in the test pane (or an approved channel, if one is later authorised) on the conference machine.
- [ ] Decide whether to export the agent into a dedicated solution for ALM.
