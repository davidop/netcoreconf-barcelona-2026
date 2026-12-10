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

## Evaluation 2026-12-10 — architecture diagram (#5) and Q&A appendix (#14–#16)

- **Base commit:** `7ecc495` (`main`) plus the changes in branch `feat/slides-use-case-concepts`.
- **Environment:** Windows 11, Playwright 1.65.2 with Chromium, axe-core 4.14.1; built deck served with `vite preview`, synthetic data only, no local API running, no Azure access.
- **Scope:** slides 1–16 (the 13 talk slides and the three appendix slides), same axe tags and reduced-motion emulation as the 2026-12-09 run; portrait reading mode (390 × 844) on all 16 slides; new `e2e/concepts.spec.ts`.
- **Design choices for assistive technology:** the #5 diagram is a `figure` whose `figcaption` (visually hidden) states the whole flow, including that human approval is not implemented, and the visual layer is `aria-hidden`. The appendix use case is an ordered list read in flow order with decorative arrows. The scenario and "why" tables use `th scope` and a caption. Outcomes carry text and a symbol as well as colour (✓ PASS, ✕ DENY, ↩ back to v1).

| # | Check | Where | Result |
| --- | --- | --- | --- |
| 1 | axe, WCAG 2.2 A/AA tags | Slides 1–16 | No violations |
| 2 | Official icons load (no broken image), 7 on #5 | #5, #14 | Pass |
| 3 | Text alternative of the diagram present and names the unimplemented approval | #5 | Pass |
| 4 | Portrait reading mode without sideways scroll | Slides 1–16 | Pass |
| 5 | Visual check at 1920 × 1080 and 1280 × 720, nothing past the footer rule or under the event logo | #5, #14–#16 | Pass after two layout fixes |

**Not assessed:** screen-reader session on the new slides, contrast of the small labels over the template's gradient (manual), and projection on the venue projector.

## Evaluation 2026-12-10 — storytelling order (19 slides, no appendix)

- **Base commit:** `a646876` (`main`) plus the changes in branch `feat/storytelling-reorder`.
- **Environment:** Windows 11, Playwright with Chromium and axe-core as in the previous run; built deck served with `vite preview`, synthetic data only, no local API running, no Azure access.
- **Scope:** slides 1–19 with the same axe tags and reduced-motion emulation; portrait reading mode (390 × 844) on all 19 slides; new checks for #4, #5, #16, #18 and #19.
- **Design choices for assistive technology:**
  - The cases on #4 are an ordered list. The case number is `aria-hidden` because the order already carries it. The "configure → govern" scale under the list is decorative and is also stated in the slide title («de menos a más»).
  - #16 is a table with `th scope` and a caption.
  - #18 is a single link whose name includes the repository address. The QR inside it keeps its own alt text.
  - The feedback QR on #19 has alt text and a text fallback if the image is missing.
  - The new grids (`.cases`, `.gaps`, `.demos`) collapse to one column in portrait reading mode.

| # | Check | Where | Result |
| --- | --- | --- | --- |
| 1 | axe, WCAG 2.2 A/AA tags | Slides 1–19 | No violations |
| 2 | Portrait reading mode without sideways scroll | Slides 1–19 | Pass |
| 3 | Feedback QR loads and has alt text; repository QR moved to #18 | #18, #19 | Pass |
| 4 | Visual check at 1280 × 720, nothing past the footer rule | #4, #5, #16, #18, #19 | Pass after enlarging #4 and #5 |

**Not assessed:** screen-reader session on the new slides, contrast of the small labels over the template's gradient (manual), and scanning the feedback QR with a phone from the back of the room.

## Evaluation 2026-12-10 — accent contrast, gate colour and 11 px text floor

- **Commits under test:** `f77d4ed` (merged in PR #127), then `75797a3`, `c2ad4da`, `e0a756a` and the commit that adds this revision of the entry (PR #129), all on branch `fix/accent-contrast-gate-colour`.
- **Environment:** Windows 11, Playwright 1.65.2 with Chromium, axe-core 4.14.1, Impeccable 4.10.0 rendered detector. Deck served with `slidev` for the detector and the fit check, and with `vite preview` for the E2E suite. Synthetic data only; the comparison panel on #12 was fed a stubbed local API using the strings the real API returns. No Azure access.
- **Scope:** all 19 slides. Each check ran at the viewports given in its row: the detector at 1920 × 1080 and 390 × 844, the fit check at 1920 × 1080 and 1280 × 720, axe at the Playwright default (1280 × 720).
- **Manual evaluation:** none. Every result below is automated or calculated.
- **Changes assessed:**
  - The stage accents (`--nc-muted` #e2d9f6, `--nc-warm` #ffd6a8, `--nc-pink` #ffd0f2) keep their hue and are lightened.
  - The bottom-right glow of both fallback gradients drops from .7 to .55 alpha.
  - Label opacity is removed on #1 and #19.
  - The gate value on #11 takes its state colour.
  - Projected text has an 11 canvas px floor. Two exceptions: the speaker cue, which renders only in the presenter view, and the YAML icon tiles on #7 and #9. #9 now names the format in its readable label («Política YAML»).
  - The #7 architecture lanes use `h2`.
  - The #11 footer error wraps instead of being cut with an ellipsis; when it takes two rows, the mascot gives up the height so the label and the Guardian chips stay inside the console.
  - On #12 the «NO constituye autorización» line follows the verdict, and the decision box has `role="group"` so that it exposes its name (not verified with a screen reader).
  - On #10 and #15 the enlarged-capture panel starts below the event logo (y = 75 canvas px) instead of covering its lower edge, and the slide behind it is hidden so nothing shows through the gap; the title stays.
  - Two `<small>` labels that the UnoCSS reset drew at 80 % (#11 «Supervisor multiagente» 10.4 px, #12 subtitle 9.6 px) are set to 11 px. On #9 the YAML tile is `aria-hidden`, since the label now names the format.

| # | Check | Where | Result |
| --- | --- | --- | --- |
| 1 | Accent contrast by calculation against the lightest background measured behind text on the official artwork (#7d3dcd) | Token values (calculation, not measured per slide) | 4.51–4.55:1 (before: 3.46–4.04:1) |
| 2 | Accent contrast by calculation at each glow peak of the fallback gradient | Fallback gradient (phone reading mode, or a build without the organiser asset) | Lowest 4.58:1 at the bottom-right glow (before: 4.27:1). The large DENY word reaches 3.09:1 there. |
| 3 | Impeccable detector, `low-contrast` | Slides 1–19 at 1920 × 1080 and 390 × 844, first scroll position | 0 (before: 6) |
| 4 | Text under 11 px: computed `font-size` of every visible text element (Playwright script), plus the Impeccable detector | Initial state of slides 1–19 at 1280 × 720 (script); console result states on #11 and #12 checked by reading the CSS; the detector as in row 3 | Only the YAML icon tiles (#9 8.8 px, #7 9.0 px), by design. The presenter-only speaker cue (8–10 px) is not on the projected slide. The detector had missed two 80 % `<small>` labels, now fixed. |
| 5 | Gate value conveys state by text as well as colour | #11 | Pass (PASS / DENY / PENDING / WAITING) |
| 6 | Nothing clipped by a fixed-height console or past the canvas | 1920 × 1080 and 1280 × 720 (the same 980 px canvas scaled): #11 replay scenarios and its footer messages, including the longest API error («Sin conexión con la API local…», two rows) and a forced two-row case; #12 four missions with a stubbed API; #1 and #19 without artwork. #11 also at 390 × 844. | Pass, except the decision box in two #12 missions (below). The #12 API-error state was not checked. |
| 7 | axe, WCAG 2.2 A/AA tags | Slides 1–19 at 1280 × 720 | No violations |
| 8 | Heading order on the #7 diagram source | #7 | `h1` → `h2` in the source. The lanes sit inside the `aria-hidden` visual layer, so assistive technology hears the figcaption, as before; this is source hygiene, not an assistive-technology fix. |

- **Known limits:**
  - axe reports text over the background image or gradient as "incomplete", so rows 1–3 rest on calculation and on the Impeccable detector, not on axe.
  - Row 1 rests on one sampled pixel of the artwork.
  - On #12, the decision box still scrolls in the PASS mission (116 px of content in a 64 px box) and in the missing-evidence mission (88 in 64). It was already scrolling before these changes, in a 53 px box. It is keyboard-focusable with a visible focus ring. By screenshot inspection, the verdict and the not-authorisation line are visible without scrolling; only the reason and proposed change scroll. Whether the scrollbar shows depends on the OS.

**Not assessed:**

- Phone reading mode at every scroll position.
- The venue projector, including whether amber, pink and lavender stay distinguishable at their new lightness.
- A screen-reader session.
- 200 % and 400 % zoom.
- A keyboard-only run of the deck.
