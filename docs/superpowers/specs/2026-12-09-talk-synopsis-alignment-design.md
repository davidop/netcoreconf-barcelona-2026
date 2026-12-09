# Talk alignment with the Sessionize synopsis — design

**Date:** 2026-12-09 · **Size:** small change · **Status:** awaiting owner approval

## Intent

Attendees leave knowing **how to govern agent improvements with evidence**: measure, propose, evaluate against the same evidence, let rules block what is not allowed, have a person approve, publish, monitor, roll back. They should be able to apply this loop on Monday with tools they already have, with or without MerlinOps.

The published Sessionize synopsis (level **Intermediate**) promises a demo "en Copilot Studio y Azure Application Insights", version comparison by quality/latency/consumption, "cuándo dejar que razone y cuándo convertir una secuencia en un workflow", and human oversight, permissions, traceability, versioning, approval and rollback. Today's script spends ~26 min in the Slidev #8 panel with the .NET engine; Copilot Studio is optional (mode B) and Application Insights never appears on stage.

## Goals

- Structure the talk around the governance loop; each act shows one step.
- Show real Copilot Studio and Application Insights evidence from the designated development environment.
- Run Act 2 (DENY) live from the Copilot Studio agent, with Érika as the person proposing, and show that same mission in Application Insights.
- Make the missing steps (measure, human approval, monitor) explicit without building new features.
- Add the "reason or workflow?" beat.
- Lower visible jargon for the Intermediate, M365-first audience.

## Non-goals

- No changes to the MerlinOps engine, policies or API contract.
- No new approval feature in the API.
- No agent-level Copilot Studio telemetry configuration (it would be another connection change three days before the talk).
- No new Copilot Studio publish.

## Anti-goals (failure even if it "works")

- Claiming native Copilot Studio self-learning; keep "mejora supervisada inspirada en self-learning".
- Presenting mockups as captures, or synthetic data as real.
- Érika approving her own proposal; a technical PASS presented as approval.
- Breaking slide numbering (`/7`, `/8`, `/9`, `/13` are used by `e2e/mission.spec.ts`, the runbook and `conference-narrative.test.mjs`).
- Any capture showing tenant IDs, subscription IDs, environment names, endpoints or personal data.

## Constraints

- Three days left; full rehearsals on 10 and 11 December. Anything not rehearsed twice does not go on stage.
- Every cloud action (connection, test set, evaluation run, draft change) needs the owner's explicit confirmation for that action, only in the designated development tenant/environment. Portal reads for captures are read-only.
- `docs/status.md` is the source of truth for what is real; slide copy and presenter script in Spanish.
- Accessibility: captures need alt text and readable contrast at 16:9; reduced-motion behaviour unchanged.

## Approaches considered

| | Approach | Trade-off |
|---|---|---|
| **A (chosen)** | Reuse existing slides, keep numbering | Nothing breaks; #6 and #11 get denser |
| B | Insert new slides where they belong | Cleaner, but renumbers #7/#8: rewrite E2E, runbook, Conference Mode, status references |
| C | Insert new slides only after #10 | Only `/13` moves; fallback if A looks crowded in the 10 Dec rehearsal |

Earlier choice on stage evidence: **mixed (C in the discussion)** — keep the three MerlinOps acts and add real captures of the native loop, rather than a Copilot Studio-first live demo (too much live risk) or MerlinOps-only (no Monday tools for the M365 audience).

## Decisions

**Slide mapping (numbering unchanged):**

| Slide | Today | After |
|---|---|---|
| #5 | Architecture, says Copilot Studio/Foundry "PENDIENTE" | Updated to 9/12 state (agent → connector → hosted API; Foundry explains only locally) + "¿razonar o workflow?", labelled illustrative: v1 repeats steps as when each step is decided anew (9 calls, a fixed synthetic sequence — no agent chooses them), v2 fixed sequence (4); the model explains, the rule decides |
| #6 | Los tres hechizos | **El ciclo**: measure → propose → evaluate → rules → human approval → publish → monitor → roll back, with the three acts marked; capture of Copilot Studio Evaluate comparison (Érika) and Application Insights (David) |
| #9 | "GitHub Policy-as-Code" | Fixed: YAML policies evaluated in .NET |
| #11 | ¿Cómo probamos que ha mejorado? | **Vuelta al ciclo**: PASS mission capture ending in `AWAITING_HUMAN_REVIEW`; approval told as-is ("en vuestra empresa: aprobación en Teams/Power Automate con Entra; aquí no está construido"); capture of Copilot Studio publish history as the real gate |
| #12 | Qué probar antes de darlo por bueno | **Qué hacer el lunes**: the loop as a checklist with native tools |

**Stage minutes** (implementation ruling: #4–#5 at 5–8 and #6 at 8–11, to keep navigation linear): 0–5 opening · 5–8 #4–#5 compressed · 8–11 the loop (#6) · 11–20 Act 1 (from 13 to 9 min) · 20–27 Act 2 live from the agent + its trace in Application Insights · 27–33 Act 3 · 33–40 back to the loop (#11–#12) · 40–45 close.

**Act 2 live:** Érika asks the agent (her own connection) for 8 retries → DENY → `BLOCKED`; Two agent turns (`SubmitMission`, then `GetMission` for the decision and `traceId`). Ingestion takes about five minutes, so David notes the `traceId` in Act 2 and runs the live search at the start of #11. Fallback: Slidev #8 `incident-policy-block` as today plus a capture of an earlier DENY mission.

**Roles:** unchanged. Érika presents the Evaluate capture and launches every act; David reads Application Insights, tells the approval as-is and reveals the DENY.

**Captures (real, development environment):**

1. Evaluate: small test set (4–6 cases) on the demo agent; one run against the published version (v1), one against a draft with changed instructions (v2); capture the comparison. Draft is never published and is reverted afterwards.
2. Application Insights: existing API telemetry, transaction search by `traceId` for a DENY mission.
3. PASS mission ending in `AWAITING_HUMAN_REVIEW`.
4. Copilot Studio publish history (existing 9/12 publish; no new publish).

Stored under `slides/public/captures/`, IDs and names redacted, labelled "Captura real · entorno de desarrollo · datos sintéticos".

**Owner-confirmed cloud steps (one confirmation each):** Érika's connection; test set creation; each evaluation run; the draft instruction change and its revert; one Act 2 rehearsal from the channel Érika will use.

**Calls made by Claude (correct if wrong):** jargon (fixture, manifiesto, SHA-256, fail-closed) moves to presenter notes; new Érika lines marked **(borrador)** pending her review; the synopsis is recorded in `docs/conference-mode.md`; a dated entry is added to `docs/status.md`; existing tests are kept and a narrative test asserts captures are labelled and have alt text.

## Files touched

`slides/slides.md` (#5, #6, #9, #11, #12), `slides/public/captures/*`, `slides/tests/conference-narrative.test.mjs`, `docs/demo-runbook.md`, `docs/conference-mode.md`, `docs/status.md`.

## Left to the builder

Exact slide copy and layout, the test-set cases and the v2 instruction change (must relate to the incident story), capture cropping, and draft Érika lines.

## Open, not blocking

- Channel for Act 2: test pane, Teams or Microsoft 365 Copilot (decide after Érika's connection works).
- Érika's review of her lines; venue network or mobile hotspot for the live act.
