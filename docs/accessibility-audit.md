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
| Semantic labels, contrast and HTML rules | Project-specific evaluation | Pending |
| Keyboard / focus and no trap | Manual keyboard test, where applicable | Pending |
| Screen reader and text scaling | NVDA/VoiceOver or platform equivalent | Pending |
| Motion, non-color cues, alternatives | Manual evaluation including reduced motion | Pending |
| Critical user journeys or content | Manual task-based review using synthetic data | Pending |

## CI and release gate
The separate accessibility baseline workflow enforces existence of the policy sections. It does not test the rendered application, media or CLI behavior. Existing workflows are unchanged. Review actual artifacts and classify findings before introducing a regression threshold; do not mark a release accessible solely from a green workflow. Keep reports free of secrets and private data.

For every subsequent evaluation record date, commit, test environment, exact scope, findings, manual result, issue links and remediation verification. Escalate critical issues and document exceptions with owner and review date.
