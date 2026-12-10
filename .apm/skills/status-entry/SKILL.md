---
name: status-entry
description: Write a dated, evidence-linked update at the top of docs/status.md after a feature, deployment, cloud change or verification. Keeps the established Spanish format and states what is real, local, synthetic, not deployed or pending. Use whenever work changes what MerlinOps can really do, or when asked to record status.
---
# Status entry

`docs/status.md` is the single record of what is real, local, synthetic or not connected. Every new feature needs an evidence-linked entry there. An entry says only what this session ran or verified.

## Before writing

1. Re-read the top of `docs/status.md` from disk right before editing. Other sessions add entries in parallel; never write from a copy read earlier.
2. Collect the evidence from this session: test and build output with real counts, smoke tests, read-only checks, and which actions the owner confirmed. If a suite was not run, either run it or leave it out. Never copy counts from older entries.
3. Find the doc that holds the detail (design spec, runbook, `live-hosting.md`, `copilot-studio-compatibility.md`...) and link to it instead of repeating it.

## Format

Insert one blockquote paragraph right below the `# Implementation status` heading, newest first, in Spanish (code identifiers in backticks):

```markdown
> **Actualización AAAA-MM-DD (<tema>, <alcance>):** <qué cambia>. <qué es real y qué no>. Evidencia en local: <suite N/N, ...>. <qué no se ha desplegado ni publicado>. Pendiente: <siguientes pasos; marca los que necesitan confirmación del propietario>.
```

- Date: today's absolute date, never "hoy" or "ayer".
- `<alcance>` follows the existing wording: `solo en local`, `local`, `solo lectura`, `solo documentación`, `solo en Slidev`, or the cloud action taken (`despliegue`, `conector`...).
- Content, in this order:
  1. What changed, with links.
  2. Its real state: LIVE, local, SIMULATED or synthetic.
  3. The evidence.
  4. What was not deployed, published or connected.
  5. What is pending.
- For a cloud change, say it was done "con la confirmación del propietario" for each step, and link the evidence doc.
- Keep it to one paragraph. Detail belongs in the linked doc.

## Never write

- Tenant or subscription IDs, environment names, endpoints, connection references, tokens, user data or raw telemetry. Use resource roles ("la Container App", "el entorno de la demo") instead.
- LIVE, "funciona en Teams" or "conectado" without verification from this session or a linked record.
- Savings, tokens, latency or cost as real unless measured and labelled with its source. Say that synthetic numbers are synthetic.
- A PASS or a simulated approval described as an approval.
- Érika as a beginner in Copilot Studio. Roles are fixed: she proposes and runs, David reviews and blocks.

## After writing

- Do not rewrite older entries. If one turns out wrong, add a correction in the new entry. Edit the old one only to point to the correction.
- Run `python tools/check_docs.py` for the links.
- Commit the entry with the change it describes. If `docs/status.md` conflicts on rebase, keep both entries, newest first.
