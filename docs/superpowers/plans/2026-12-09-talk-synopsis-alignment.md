# Talk synopsis alignment Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restructure the 45-minute talk around the governance loop, with real development-environment captures and Act 2 live from the Copilot Studio agent, without changing slide numbering or the MerlinOps engine.

**Architecture:** Slide content changes in `slides/slides.md` (#5, #6, #9, #10, #11, #12). Captures are declared in one manifest, `slides/data/captures.json`, and rendered by one component, `CaptureFrame.vue`, which shows a visible "CAPTURA PENDIENTE" box until a real file exists, so a mockup can never pass as a capture. Presenter docs follow the new minutes. Cloud captures are a separate, owner-confirmed manual task.

**Tech Stack:** Slidev + Vue 3, `node:test` narrative tests, Playwright E2E.

**Spec:** `docs/superpowers/specs/2026-12-09-talk-synopsis-alignment-design.md`

## Global Constraints

- Slide numbering MUST NOT change: `/7` Mission Control, `/8` incident comparator, `/9` governance, `/13` thanks.
- Slide copy and presenter script in Spanish; code comments and developer docs in English.
- No changes under `src/`, `policies/`, `contracts/`, `infra/`.
- Never write "self-learning nativo" as a capability; the phrase is "mejora supervisada inspirada en self-learning".
- Capture label, verbatim: `Captura real · entorno de desarrollo · datos sintéticos`.
- Pending placeholder, verbatim: `CAPTURA PENDIENTE`.
- Approval copy on #11, verbatim: `En vuestra empresa: aprobación en Teams o Power Automate con Entra. Aquí no está construido.`
- New Érika lines are marked `(borrador)` in the runbook.
- Images resolve through `import.meta.env.BASE_URL` (GitHub Pages builds with a non-root base).
- No tenant IDs, subscription IDs, environment names, endpoints or personal data in any committed file or capture.
- Every cloud action in Task 5 needs the owner's explicit confirmation for that specific action, in the designated development tenant only.

## Review Focus

- GitHub Pages build (`npm run build:pages`) with a capture present: the image must load under the Pages base path, not 404 → test in Task 1 asserts `CaptureFrame.vue` uses `import.meta.env.BASE_URL`.
- A capture marked `captured` whose file is missing or lacks alt text → test in Task 1 fails the suite.
- Denser #6 and #11 at 1280×720: text must stay visible without overflow → E2E in Task 2 checks the key headings are visible at the default viewport.
- Act 2 live fails on stage (403 for Érika's connection, 429 because a rehearsal mission is still running, venue network) → Task 3 runbook gives the fallback sequence for each.
- A capture leaking an ID or a name → Task 5 has a manual redaction check before commit.

---

### Task 1: Capture manifest and `CaptureFrame` component

**Files:**
- Create: `slides/data/captures.json`
- Create: `slides/components/CaptureFrame.vue`
- Create: `slides/tests/captures.test.mjs`

**Interfaces:**
- Produces: `captures.json` = array of `{ id: string, file: string /* relative to slides/public */, alt: string, status: "pending" | "captured", owner: "erika" | "david" }`. Ids, exactly: `evaluate-compare`, `appinsights-deny`, `mission-pass-review`, `publish-history`.
- Produces: `<CaptureFrame id="evaluate-compare" />`; renders `<figure>` with `<img alt>` + `<figcaption>` holding the label when `captured`; renders a bordered box with `CAPTURA PENDIENTE` and the alt text when `pending`.

- [ ] **Step 1: Write the failing test** `slides/tests/captures.test.mjs`

```js
test('Cada captura declarada es real o está marcada como pendiente', () => {
  const captures = JSON.parse(load('../data/captures.json'))
  assert.deepEqual(captures.map(c => c.id).sort(),
    ['appinsights-deny','evaluate-compare','mission-pass-review','publish-history'])
  for (const c of captures) {
    assert.ok(c.alt.length >= 20, 'Alt demasiado corto: ' + c.id)
    assert.ok(['pending','captured'].includes(c.status))
    if (c.status === 'captured') assert.ok(existsSync(new URL('../public/' + c.file, import.meta.url)), 'Falta ' + c.file)
  }
})
test('CaptureFrame etiqueta las capturas y respeta la base de Pages', () => {
  const vue = load('../components/CaptureFrame.vue')
  assert.match(vue, /Captura real · entorno de desarrollo · datos sintéticos/)
  assert.match(vue, /CAPTURA PENDIENTE/)
  assert.match(vue, /import\.meta\.env\.BASE_URL/)
})
```

- [ ] **Step 2: Run** `cd slides && npm test` — Expected: FAIL (files missing).
- [ ] **Step 3: Create `captures.json`** with the four ids, all `status: "pending"`, files under `captures/` (`captures/evaluate-compare.png`, etc.), Spanish alt text describing what the capture will show; owner `erika` for `evaluate-compare`, `david` for the rest.
- [ ] **Step 4: Create `CaptureFrame.vue`** following the pending pattern in `components/ConferenceSponsors.vue`; import the JSON, look up by `id`.
- [ ] **Step 5: Run** `npm test` — Expected: PASS.
- [ ] **Step 6: Commit** `feat(slides): capture manifest and labelled CaptureFrame`

### Task 2: Slide content (#5, #6, #9, #10, #11, #12)

**Files:**
- Modify: `slides/slides.md` (slides #5 "La arquitectura detrás del hechizo", #6 "Los tres hechizos", #9 "El escudo de la gobernanza", #10 "El hechizo que salió mal", #11 "¿Cómo probamos que ha mejorado?", #12 "Qué probar antes de darlo por bueno")
- Modify: `slides/tests/conference-narrative.test.mjs`
- Modify: `slides/e2e/mission.spec.ts`

**Interfaces:**
- Consumes: `<CaptureFrame id>` from Task 1.

- [ ] **Step 1: Add failing narrative test** in `conference-narrative.test.mjs`:

```js
test('Las slides siguen el ciclo de gobernanza de la sinopsis', () => {
  const slides = load('../slides.md')
  assert.match(slides, /# El ciclo/)
  assert.match(slides, /¿Razonar o workflow\?/)
  assert.match(slides, /<CaptureFrame id="evaluate-compare"/)
  assert.match(slides, /<CaptureFrame id="appinsights-deny"/)
  assert.match(slides, /<CaptureFrame id="mission-pass-review"/)
  assert.match(slides, /<CaptureFrame id="publish-history"/)
  assert.match(slides, /En vuestra empresa: aprobación en Teams o Power Automate con Entra\. Aquí no está construido\./)
  assert.match(slides, /# Qué hacer el lunes/)
  assert.doesNotMatch(slides, /GitHub Policy-as-Code/)
  assert.doesNotMatch(slides, /REST protegido \(PENDIENTE\)/)
  assert.equal((slides.match(/^---$/gm) || []).length, LAYOUT_SEPARATORS_BEFORE_CHANGE)
})
```
Set `LAYOUT_SEPARATORS_BEFORE_CHANGE` to the count of `^---$` lines in `slides.md` before editing (count it first; this pins the slide count so numbering cannot drift).

- [ ] **Step 2: Run** `npm test` — Expected: FAIL on the new test only.
- [ ] **Step 3: Edit the slides**, per the spec's mapping table:
  - #5: Copilot Studio node → "conector con Entra · probado desde el panel de prueba"; Foundry node → "explica en local · no decide"; add a two-column "¿Razonar o workflow?" block (v1: pasos repetidos, como cuando se decide cada vez · 9 llamadas / v2: secuencia fija · 4; "el modelo explica, la regla decide"; labelled "Ilustrativo · secuencias sintéticas predefinidas").
  - #6: title `El ciclo`; eight steps in a row with Act 1/2/3 markers over evaluar / reglas / volver atrás; `<CaptureFrame id="evaluate-compare" />` and `<CaptureFrame id="appinsights-deny" />`; one caption "mejora supervisada inspirada en self-learning".
  - #9: replace "GitHub Policy-as-Code" with "Políticas YAML evaluadas en .NET".
  - #10: visible text says "la huella coincide"; move "SHA-256" and "manifiesto" to the HTML comment notes.
  - #11: title `Vuelta al ciclo`; `<CaptureFrame id="mission-pass-review" />`, the approval copy verbatim, `<CaptureFrame id="publish-history" />`.
  - #12: title `Qué hacer el lunes`; the loop as a six-item checklist naming native tools (Evaluate, Monitor, Application Insights, publicación con revisión, reglas fuera del modelo, plan de vuelta atrás).
  - Update each touched slide's `<SpeakerCue>` so Érika presents Evaluate and David Application Insights and the approval.
- [ ] **Step 4: Run** `npm test` — Expected: PASS (all tests, including the existing two).
- [ ] **Step 5: Add E2E** in `mission.spec.ts`: `test('El ciclo y la vuelta al ciclo se leen y etiquetan las capturas', ...)` — goto `/6`, expect heading `El ciclo` visible and text `CAPTURA PENDIENTE` or `Captura real · entorno de desarrollo · datos sintéticos` visible; goto `/11`, expect the approval copy visible; goto `/12`, expect heading `Qué hacer el lunes`.
- [ ] **Step 6: Run** `npm run build && npx playwright test` — Expected: build OK, all E2E pass (existing 12 + 1).
- [ ] **Step 7: Commit** `feat(slides): governance loop on #6, #11 and #12; #5 updated to 9/12 state`

### Task 3: Presenter documents

**Files:**
- Modify: `docs/demo-runbook.md` (minutes table, Act 1, Act 2, new "Vuelta al ciclo" section, close)
- Modify: `docs/conference-mode.md` (cronograma table; new section "Sinopsis publicada en Sessionize" replacing the line that says it is unverified)
- Modify: `docs/status.md` (dated entry at the top)
- Test: `slides/tests/conference-narrative.test.mjs`

- [ ] **Step 1: Add failing assertions** to the existing runbook test: `assert.match(script, /Application Insights/)`, `assert.match(script, /traceId/)`, `assert.match(script, /403/)`, `assert.match(script, /429/)`; and to the first test: `assert.match(mode, /Sinopsis publicada en Sessionize/)`, `assert.match(mode, /Intermedio/)`.
- [ ] **Step 2: Run** `npm test` — Expected: FAIL.
- [ ] **Step 3: Edit the runbook**: minutes 0–5 / 5–8 / 8–11 / 11–20 / 20–27 / 27–33 / 33–40 / 40–45 from the spec. Act 2: Érika asks the agent for 8 retries with her own connection; David searches the mission by `traceId` in Application Insights. Fallbacks: 403 (Érika's connection not authorised) → #8 `incident-policy-block` + `appinsights-deny` capture; 429 (a mission still running) → wait for the earlier mission to finish or use the fallback; no network → same fallback. New Érika lines for #6, Act 2 and #11 marked `(borrador)`. Keep every existing `#7`, `#8`, `SHA-256` and scenario-id mention the current test needs.
- [ ] **Step 4: Edit Conference Mode**: new cronograma; synopsis section quoting title, level "Intermedio" and a short paraphrase of the four promises (no full copy of the abstract text).
- [ ] **Step 5: Add the status entry**: "Actualización 2026-12-09 (charla alineada con la sinopsis)", listing what changed and that captures are pending until Task 5.
- [ ] **Step 6: Run** `npm test` — Expected: PASS.
- [ ] **Step 7: Commit** `docs(talk): runbook, Conference Mode and status follow the governance loop`

### Task 4: APM-generated files check

**Files:** none expected.

- [ ] **Step 1:** Confirm no task edited `AGENTS.md`/`CLAUDE.md` (generated by `apm compile`). Run `git diff --name-only main...HEAD` — Expected: no `AGENTS.md`, `CLAUDE.md` or `.apm/` paths. If roles or rules had to change, edit under `.apm/` and run `apm compile` + `apm install` instead.

### Task 5: Real captures (manual, owner-confirmed, Chrome)

Not for a subagent: each cloud step stops and asks the owner first.

**Files:**
- Create: `slides/public/captures/{evaluate-compare,appinsights-deny,mission-pass-review,publish-history}.png`
- Modify: `slides/data/captures.json` (flip `status` to `captured` per file)

- [ ] **Step 1:** Verify the signed-in tenant is the designated development tenant before any action.
- [ ] **Step 2 (confirm):** Create Érika's connection to the connector. Verify one mission with her identity.
- [ ] **Step 3 (confirm):** Create a 4–6 case test set on the demo agent, cases about the INC-2042 story.
- [ ] **Step 4 (confirm):** Run it against the published version.
- [ ] **Step 5 (confirm):** Change the draft instructions (v2, related to the incident story). **(confirm)** Run the same test set against the draft. Capture the comparison → `evaluate-compare.png`. **(confirm)** Revert the draft. Never publish.
- [ ] **Step 6 (read-only):** Application Insights transaction search by `traceId` of a DENY mission → `appinsights-deny.png`; a PASS mission ending in `AWAITING_HUMAN_REVIEW` → `mission-pass-review.png`; Copilot Studio publish history → `publish-history.png`.
- [ ] **Step 7: Redaction check:** open each PNG; no tenant/subscription IDs, environment names, endpoints, emails or names other than the two speakers. Crop or blur before saving.
- [ ] **Step 8:** Flip each entry to `captured`; run `npm test && npm run build:pages && npx playwright test` — Expected: all pass.
- [ ] **Step 9: Commit** `feat(slides): real development-environment captures`

### Task 6: Rehearsal gate

- [ ] **Step 1 (confirm):** Run Act 2 once from the channel Érika will use; record channel, result and `traceId` (not committed if it identifies a user).
- [ ] **Step 2:** Update the status entry with the result; open the PR from `docs/talk-synopsis-alignment` with test scope and results (accessibility: what was and was not checked in a browser).
