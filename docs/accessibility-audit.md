# Accessibility audit and evidence register

Baseline inventory: 2026-11-29; source ref fec4fb7f0d5d5cc3e87ee5d799aa5ff6f52096e6.

- Scope: Slidev presentation, read-only Mission Control, 3D wizard and synthetic/replay visualizations.
- Verified inventory: repository source inspected; no standalone web page selected.
- Initial conformance: **unknown**. No manual assistive-technology tests or browser results recorded as of proposal.
- Priority assessment: Keyboard access to presenter controls, textual equivalents for 3D and telemetry, live announcements, reduced motion and static fallback. LIVE/Azure changes are not authorized. Browser audit must use the existing Slidev build and synthetic data; not covered by this baseline.

## Acceptance matrix

| Check | Method | Initial status |
| --- | --- | --- |
| Policy, reporting and ownership | CI structure check | Pending CI |
| Semantic labels, contrast and HTML rules | axe-core on the 13 projected slides | Automated pass, 2026-12-09 (see below) |
| Keyboard / focus and no trap | Playwright keyboard checks on #8; manual pass | Automated pass on #8 controls; manual pass pending |
| Screen reader and text scaling | NVDA/VoiceOver or platform equivalent | Pending |
| Motion, non-color cues, alternatives | Reduced-motion emulation; manual evaluation | 3D fallback automated; manual pending |
| Critical user journeys or content | Manual task-based review using synthetic data | Pending |

## CI and release gate
The separate accessibility baseline workflow enforces existence of the policy sections. It does not test the rendered application, media or CLI behavior. Existing workflows are unchanged. Review actual artifacts and classify findings before introducing a regression threshold; do not mark a release accessible solely from a green workflow. Keep reports free of secrets and private data.

For every subsequent evaluation record date, commit, test environment, exact scope, findings, manual result, issue links and remediation verification. Escalate critical issues and document exceptions with owner and review date.

## Evaluation 2026-12-09 — automated browser audit (issue #26)

- **Commit under test:** `515484d` (branch `docs/talk-synopsis-alignment`) plus the fixes in this change.
- **Environment:** Windows 11, Node 24.22.0, Playwright 1.65.2 with Chromium, axe-core 4.14.1 via `@axe-core/playwright`. Built deck served with `vite preview` (same as the E2E job), synthetic data only, no local API running, no Azure access.
- **Scope:** the projected view of slides 1–13, dark colour scheme, reduced motion emulated. Rules: tags `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`, `wcag22aa`, limited to the active slide (`.slidev-page-N`). Additional states: Mission Control (#7) while a synthetic replay plays; the mission panel (#8) operated by keyboard, including the error state when no local API answers; the 3D wizard (#4) under reduced motion.
- **Reproduce:** `cd slides && npx playwright test e2e/a11y.spec.ts`. The CI `browser` job runs it with the rest of the E2E suite.

### Findings

| # | Rule / check | Where | Impact | Result |
| --- | --- | --- | --- | --- |
| 1 | `label-content-name-mismatch` (WCAG 2.5.3 Label in Name) | Cover (#1): the two speaker links and the GitHub link; thanks (#13): the GitHub link | serious | **Fixed.** The links had an `aria-label` that did not contain their visible text. They now take their name from the visible text. The portraits inside the speaker links are decorative (`alt=""`), because the name is already written next to them, and a visually hidden «(perfil de LinkedIn)» keeps the destination. |
| 2 | Every other axe rule in scope | Slides 1–13 | — | No violations |
| 3 | Keyboard: scenario select → «Ejecutar v1 vs v2» with Tab, visible focus ring | #8 | — | Pass |
| 4 | Error announced with `role=alert` when the local API is down, still axe-clean | #8 | — | Pass |
| 5 | Provenance announced in a `status` region while the replay plays, still axe-clean | #7 | — | Pass |
| 6 | Reduced motion replaces the WebGL canvas with a static SVG inside a named `img` | #4 | — | Pass |

### Residual limitations (not assessed; no conformance claim)

- No screen-reader session (NVDA, Narrator, VoiceOver) and no text scaling or 400 % zoom test.
- axe covers only part of WCAG 2.2 AA. Contrast of text over images and gradients, the meaning of the 3D animation and the captures (`CaptureFrame`) need a manual review.
- Slidev's presenter view (`/presenter/…`), the overview and its own navigation controls are not audited; they are not projected.
- The mission panel was audited without a running API. The PASS/DENY result states with real data were not audited in this run.
- Not tested on the venue projector, with a clicker or on a device other than the one above.
