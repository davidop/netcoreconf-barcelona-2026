# Changelog

This repository follows an evidence-first delivery model. Tags and version names will be assigned when an explicitly verified release exists.

## Unreleased — 2026-12-10 (security)

- .NET packages to 10.0.16 for CVE-2026-128145 (GHSA-jhxf-6qff-p2jg): JwtBearer, Microsoft.Data.Sqlite and Mvc.Testing, and an explicit pin of the transitive `Microsoft.Bcl.Cryptography` 10.0.16.

## Unreleased — 2026-12-10

### Dev container and Codespaces
- `.devcontainer/` with the CI toolchain (.NET 10, Node.js 22 + Playwright Chromium, Python 3.12 + APM 0.39.2, PowerShell 7, Terraform 1.10.5, Azure CLI, GitHub CLI) on a multi-arch image for Windows, macOS and Codespaces.
- README and quickstart: "Open in GitHub Codespaces" and "Open in Dev Containers" buttons.
- `.gitattributes` keeps `.devcontainer/**` and `*.sh` with LF line endings on Windows checkouts.
- `.devcontainer/devcontainer-lock.json` pins the feature versions and digests.
- E2E: the capture tests in `slides/e2e/mission.spec.ts` poll `naturalWidth` instead of reading it once, a race the slower dev-container Chromium lost every time.

## Unreleased — 2026-11-21

### Visual Microsoft-ecosystem reference makeover
- Original SVG hero, social card, MerlinOps mascot, three scenario cards and clearly labelled Mission Control illustration.
- Attributed technology vector logos and brand/trademark policy.
- Architectural poster and six Mermaid source diagrams covering modes, C4, scenario paths, approval sequence and trust boundaries.
- Rebuilt navigation-first README with working local quickstart, truthful capability matrix, visual gallery and conference links.
- Quickstart, scenario playbook, roadmap, FAQ, visual brand guide and media kit.
- Contributing, security, code of conduct, support, CODEOWNERS and GitHub Issue/PR templates.
- Added offline CI validation for local documentation links and SVG XML integrity.
- Dependabot configuration proposed for reviewed dependency updates.

### Underlying demo (earlier work)
- .NET 10, Microsoft Agent Framework graph with four deterministic local Guardian executors.
- Three synthetic scenario outcomes, SQLite run snapshots, YAML guardrails, SSE and Replay.
- Slidev Mission Control and procedural 3D MerlinOps.
- GitHub Actions for .NET, Slidev, sanitizer, Terraform validation, Playwright and manually published GitHub Pages.
- Zero Azure write operations.
