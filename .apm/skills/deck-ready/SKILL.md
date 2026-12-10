---
name: deck-ready
description: Check whether the Slidev deck is ready to present or publish. Runs the Slidev fixture tests, the build and the Playwright + axe browser E2E, reports the real counts, and covers the GitHub Pages publish step. Use before claiming the deck is ready, before merging a Slidev change, or when asked whether the deck can be published.
---
# Deck ready

The project rule is: never claim the presentation is ready without running the Slidev tests, the build and the browser E2E. This skill runs them and reports what happened. It changes no files and publishes nothing by itself.

## Run (from `slides/`)

1. Install only if `node_modules` is missing or `package-lock.json` changed: `npm install --no-audit --no-fund`. If Chromium is missing: `npx playwright install chromium`.
2. `npm test`: Node fixture tests (`slides/tests/*.test.mjs`).
3. `npm run build`: static build. If the change touches paths, assets or routing, also run `npm run build:pages`, which is what the Pages workflow builds (`GITHUB_PAGES=true`, different base path).
4. `npx playwright test`: browser E2E in `slides/e2e/`, including the axe checks in `a11y.spec.ts`. The Playwright config builds and serves the deck on port 3030 itself. Locally it reuses any server already on 3030: if one is running, stop it first or say the run used it, because a stale dev server tests old code.

Run all steps even if one fails, so the report is complete.

## Report

- One line per step with the real result, for example `Slidev 16/16`, `build OK`, `Playwright 38/38`. Copy the counts from the output; never estimate them or reuse numbers from `docs/status.md`.
- For a failure: the spec or test name, the first assertion message and the artifact path (`slides/test-results/`, `slides/playwright-report/`). Do not fix anything unless asked.
- Name any skipped or flaky tests. "Ready" means every step passed with nothing skipped.
- Accessibility: axe passing is automated evidence only. Say that the manual keyboard and screen-reader checks in `ACCESSIBILITY.md` were not part of this run, unless they were.
- State what was not checked: LIVE integrations, the deployed API and the published site are outside this run.

## Publish to GitHub Pages

Every deck change must reach GitHub Pages. `.github/workflows/pages.yml` only deploys `main` and only runs on manual dispatch, so:

1. The change goes through a PR and is merged to `main`. Merging needs the owner's go-ahead.
2. Ask the owner before dispatching, because it publishes publicly: `gh workflow run pages.yml --ref main`.
3. Follow the run (`gh run list --workflow pages.yml --limit 1`, then `gh run watch <id>`) and check that `https://davidop.github.io/netcoreconf-barcelona-2026/` loads the new version.

Report the publish result separately from the local checks. A green local run is not proof that the site is live.
