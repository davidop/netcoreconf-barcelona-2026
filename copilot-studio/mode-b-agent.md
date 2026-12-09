# Mode B agent — "MerlinOps · Aprendiz" (deleted 2026-12-09)

**Status:** deleted from the owner's Copilot Studio sandbox environment on 2026-12-09, at the owner's request. Copilot Studio deletion is permanent: the agent, its topics and its history cannot be recovered except by restoring a backup of the whole environment.

The demo agent is now the migrated copy, **"MerlinOps Aprendiz (Upgraded)"**: it keeps the three skills, has the `SubmitMission` and `GetMission` tools and is published to the presenters. See the [connection runbook](live-connection.md) and the [status](../docs/status.md).

## What the deleted agent was

A standard (classic-orchestration) agent, never published and never connected to the MerlinOps engine. Every reply was a fixed topic message labelled `SIMULATED · Datos ficticios · Sin conexión al motor MerlinOps`, covering three phrases: INC-2042, the eight-retries proposal and rollback. It was validated in the test pane on 2026-12-08 and was never exported as a solution, so no copy exists outside the git history of this file.

Its full description (configuration, topics, validation table) is in the git history of this file, before 2026-12-09.

## What this means for the talk

- There is no longer a disconnected Copilot Studio agent ready as a fallback. Staging level **B** in [`docs/demo-runbook.md`](../docs/demo-runbook.md) used it as its example.
- Nothing in the slides or tests depends on it. The Copilot Studio captures in the slides are committed images.
