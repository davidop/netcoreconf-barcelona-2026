---
applyTo: "**"
description: Core engineering, cloud-safety and storytelling rules for the MerlinOps NetCoreConf Barcelona 2026 repository.
---

# MerlinOps · NetCoreConf Barcelona 2026

Read `docs/decisions.md`, `docs/architecture.md` and `docs/security.md` first. This file is the single source for GitHub Copilot, Claude Code and Codex; edit it under `.apm/` and run `apm compile`, never the generated `AGENTS.md` / `CLAUDE.md`.

## Talk and storytelling

- Presentation: Slidev + Vue, MerlinOps procedural 3D wizard, Mission Control modes labelled LIVE / REPLAY / SIMULATED, accessible static fallback, responsive visual storytelling.
- **Roles are fixed.** Érika is always the apprentice (*la aprendiz*): she proposes improvements, optimization and automation and runs them on stage in every act (▶ in the Slidev mission panel for Acts 1 and 3; in Act 2 she asks the Copilot Studio agent with her own connection, with ▶ in Slidev as the fallback), and never approves her own proposal. David is always Merlín: he prepares the environment (API, preflight), demands and reads the evidence, enforces quality and governance, reveals DENY, and takes over only to switch to Replay. Alternate their dialogue; stage pacing lives in `docs/demo-runbook.md`.
- "Apprentice" refers only to MerlinOps' internal engineering. Érika is a Microsoft MVP and expert in M365 Copilot and Copilot Studio: never write her lines as a beginner in her own product.
- What is real, local, synthetic or not connected today lives in `docs/status.md`; read it before writing any claim about integrations, and do not copy that state into this file.
- All synthetic data must be visibly labelled. Never present unverified savings, tokens, latency or cost as real.
- Use original assets and respect logos and trademarks; provenance and terms are in `assets/brand/README.md`.
- Presenter script and slide copy are Spanish; code comments and developer documentation are English.
- Run the Slidev tests, build and browser E2E before claiming presentation readiness.

## Cloud and security

- LIVE demo work on Copilot Studio, Microsoft Foundry and Azure is authorized by the owner **only** in the owner-designated development tenant, subscription and Copilot Studio environment. Never act on any other tenant or subscription that happens to be cached in local credentials.
- Every Azure resource creation, model deployment, Copilot Studio publish, connection change or `terraform apply` needs explicit owner confirmation for that specific action. Read-only inspection does not.
- Never commit tenant IDs, subscription IDs, environment names, connection references, endpoints, credentials, private prompts, access tokens, real user data or raw telemetry (`copilot-studio/README.md`).
- Production-sensitive actions require server-side gates, Entra authentication, RBAC and verified human approval. A simulated approval is not permission, and a technical PASS is not approval.
- Never expose the local API publicly without authentication and a security review.

## Engineering

- Runtime: C# on .NET 10, Microsoft Agent Framework preview pinned and independently compile-tested, typed events, local SQLite, fail-closed YAML policies, versioned SDK previews.
- Code that is not yet wired to real services is SYNTHETIC and must say so; it is not proof of Foundry or Copilot Studio interoperability.
- Isolate the Copilot Studio integration behind a boundary and require verified compatibility. OpenTelemetry trace IDs alone are not evidence of a real exporter.
- Preserve run provenance, DENY and rollback ordering, and safe approval semantics in tests.
- New features need automated tests, CI and an evidence-linked status update.
- Specialised guidance: the `agent-engineering`, `governance-review` and `presenter-ux` skills; `deck-ready` before claiming the deck is ready, and `status-entry` to record status. Before merging, ask the `claim-auditor` agent to review slide and doc claims and the `a11y-reviewer` agent to review UI changes.
