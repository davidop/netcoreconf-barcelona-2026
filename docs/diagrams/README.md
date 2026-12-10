# Architectural diagrams

> Diagrams distinguish **implemented local behavior** from **future LIVE design**. Dashed connections are planned, not deployed.

## Featured architecture

![Current boundaries and target architecture](../../assets/diagrams/architecture-overview.svg)

## Mermaid sources

| View | Source | Explains |
| --- | --- | --- |
| Architecture overview | [architecture-overview.mmd](architecture-overview.mmd) | Public Replay, local .NET/MAF runtime, disabled cloud connectors |
| Execution modes | [execution-modes.mmd](execution-modes.mmd) | Accurate LIVE/REPLAY/SIMULATED provenance |
| Approval sequence | [quality-approval-sequence.mmd](quality-approval-sequence.mmd) | Four-Guardian MAF fan-out and deterministic policy |
| Trust boundaries | [trust-boundaries.mmd](trust-boundaries.mmd) | Public vs presenter vs future authenticated cloud |
| Three scenarios | [scenarios.mmd](scenarios.mmd) | Savings, policy-block, rollback |
| C4 context | [c4-context.mmd](c4-context.mmd) | Bounded context model (Mermaid C4 syntax) |

## Stack diagram source

[`merlinops-stack.html`](../../assets/diagrams/merlinops-stack.html) and its PNG renders are built from [`merlinops-stack.src.html`](../../assets/diagrams/merlinops-stack.src.html) with the [stack-diagram](https://github.com/caru-ini/stack-diagram) skill (`npx skills add caru-ini/stack-diagram`). The source holds the nodes, groups, edges and text description; its `%%FONT_*%%` placeholders are replaced with the brand fonts from [`DESIGN.md`](../../DESIGN.md) (Poppins and Open Sans, from the `@fontsource` packages in `slides/`) by [`tools/inline_diagram_fonts.py`](../../tools/inline_diagram_fonts.py), and its `%%ICON_*%%` placeholders with data URIs by the skill's build step. Icon files are not stored in this repository, so a rebuild first gathers them into a folder **outside** the repository. `SKILL` below is the skill's folder (for example `~/.agents/skills/stack-diagram`) and `ICONS` is that icon folder.

1. Fetch the icons the skill can resolve:

   ```bash
   python "$SKILL/scripts/fetch_icons.py" "$ICONS" "aca:azure/container-apps" "acr:azure/container-registries" \
     "appi:azure/application-insights" slidev sqlite "ghactions:githubactions" \
     "replay:lucide/file-json" "incident:lucide/triangle-alert" "connector:lucide/plug" "blocked:lucide/octagon-x" \
     "awaiting:lucide/hourglass" "policy:lucide/file-check" "laptop:lucide/laptop" "pages:lucide/globe" \
     "maf=https://raw.githubusercontent.com/microsoft/agent-framework/main/docs/assets/SVG/Microsoft%20Foundry%20Agent%20Framework%20-%20Color.svg"
   ```

2. Copy the repository's own files: `assets/brand/{azure,dotnet,github,terraform}.svg` under the same names, `assets/brand/microsoft-mark.svg` as `msmark.svg`, `slides/public/brand/microsoft-copilot-studio.svg` as `copilot.svg`, `slides/public/brand/microsoft-foundry.svg` as `foundry.svg` and `assets/mascot/merlinops.svg` as `merlin.svg`.
3. From Microsoft's official packs, extract *Microsoft Entra ID color icon.svg* ([Entra architecture icons](https://learn.microsoft.com/en-us/entra/architecture/architecture-icons)) as `entra.svg` and *Power Platform/PowerAutomate_scalable.svg* ([Power Platform icons](https://learn.microsoft.com/en-us/power-platform/guidance/icons)) as `pautomate.svg`.
4. Check every icon against the SHA-256 prefixes in the [brand README](../../assets/brand/README.md#icons-embedded-in-the-architecture-diagram). A different hash means the upstream file changed: review it before use.
5. Inline the brand fonts (run `npm ci` in `slides/` first), build, then render both themes. `$DRAFT` is a scratch file outside the repository:

   ```bash
   python tools/inline_diagram_fonts.py assets/diagrams/merlinops-stack.src.html "$DRAFT"
   python "$SKILL/scripts/build.py" "$DRAFT" "$ICONS" assets/diagrams/merlinops-stack.html
   uv run --with playwright python "$SKILL/scripts/render_png.py" assets/diagrams/merlinops-stack.html assets/diagrams/merlinops-stack.png --scale 2
   ```

6. Look at both PNGs before committing: no arrow through text, every icon visible in the dark theme. Update the date in the diagram and in `docs/architecture.md`, and keep every state label in line with [`status.md`](../status.md). Never use the skill's public-gallery share step for this diagram.

## Sequence (rendered)

```mermaid
sequenceDiagram
  autonumber
  participant Presenter as Presenters
  participant UI as Slidev Mission Control
  participant API as .NET API (local)
  participant MAF as MerlinOps (MAF)
  participant Guards as Four deterministic Guardians
  participant Policy as YAML policy gate
  participant DB as SQLite
  Presenter->>UI: Select scenario
  UI->>API: POST /api/runs/maf-simulate
  API->>MAF: Start local simulation
  par Four fan-out branches
    MAF->>Guards: Telemetry
  and
    MAF->>Guards: FinOps
  and
    MAF->>Guards: Quality
  and
    MAF->>Guards: Governance
  end
  Guards-->>MAF: Synthetic results
  MAF-->>API: Completed events
  API->>Policy: Evaluate deterministic rules
  alt Policy DENY
    Policy-->>API: Block
    API->>DB: Store blocked run
  else Policy PASS
    Policy-->>API: Requires human approval
    Note over API,DB: Current approval is simulated; not Teams authorization
    API->>DB: Store synthetic scenario
  end
  API-->>UI: Run ID / SSE event stream
  UI-->>Presenter: Provenance = SIMULATED

```

## Execution modes (rendered)

```mermaid
flowchart TB
  Presenter["Érika and David"] --> Mode{"Select execution mode"}
  Mode --> Replay["REPLAY: published synthetic fixture"]
  Mode --> Sim["SIMULATED: local MAF graph / REST / SSE"]
  Mode -. "not available today" .-> Live["LIVE: explicit authorization + Entra + RBAC"]
  Replay --> Visual["Slidev Mission Control"]
  Sim --> Visual
  Live -. "requires separate implementation and testing" .-> Visual
  Visual --> Badge["Always show the real provenance on screen"]
  classDef future fill:#302646,stroke:#aa90c8,stroke-dasharray:5 5,color:#ddd;
  class Live future;

```

## Safety and accuracy

This example uses a real **Microsoft Agent Framework workflow graph** with deterministic executors, not live model-backed reasoning. Policy thresholds and synthetic approvals are local; they are not authorization to deploy. All Azure services in the future column require separate permission and implementation.
