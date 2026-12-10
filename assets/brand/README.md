# Technology logos, attribution and trademarks

The logos in this directory are for *technology identification* in a community conference sample, **not** an endorsement, partnership or official Microsoft product.

- `azure.svg`, `dotnet.svg`, `github.svg`, `terraform.svg`, `vue.svg`, `typescript.svg`: copied from the [Devicon project](https://github.com/devicons/devicon) on 2026-11-21; Devicon's repository code is MIT licensed. **Brand symbols and trademarks remain owned by their respective holders** and may carry additional conditions independent of the repository license. See their [license and terms](https://github.com/devicons/devicon/blob/master/LICENSE).
- `microsoft-mark.svg`: minimalist reproduction of the four-color Microsoft symbol for identification only. Microsoft and related marks are trademarks of Microsoft Corporation. Follow [Microsoft trademark and brand guidelines](https://www.microsoft.com/en-us/legal/intellectualproperty/trademarks).
- **Microsoft Copilot Studio** and **Microsoft Foundry** use Microsoft's official product icons, stored unmodified in [`slides/public/brand/`](../../slides/public/brand/) and downloaded on 2026-12-01 after accepting Microsoft's icon terms:
  - `microsoft-copilot-studio.svg` ← `CopilotStudio_scalable.svg` from the [Microsoft Power Platform icons](https://learn.microsoft.com/en-us/power-platform/guidance/icons) pack (SHA-256 prefix `c614fa6b9b7d3304`).
  - `microsoft-foundry.svg` ← `Icons/ai + machine learning/035746832-icon-service-AI-Foundry.svg` from the [Azure architecture icons](https://learn.microsoft.com/en-us/azure/architecture/icons/) pack V25 (SHA-256 prefix `fab039a771f72780`).
  - **Terms:** Microsoft permits these icons in architectural diagrams, training materials or documentation only. Don't crop, flip, rotate, distort or recolour them; always show the full product name next to the icon; never use them to represent MerlinOps or any non-Microsoft product. Microsoft reserves all other rights.
- **Microsoft Agent Framework**: Microsoft published an official logo on 2026-06-09 in [`microsoft/agent-framework` `docs/assets/SVG/`](https://github.com/microsoft/agent-framework/tree/main/docs/assets/SVG) (commit `dbfacbfc4a`; the files are named *Microsoft Foundry Agent Framework*). The repository's MIT licence covers its code, not the mark. Used unmodified in the architecture diagram below and, since 2026-12-10, on the slides (next bullet).
- **Slide icons added on 2026-12-10** for the layered architecture on slide #5 (`ArchDiagram.vue`) and the appendix use case (`UseCaseFlow.vue`). They are stored unmodified in [`slides/public/brand/`](../../slides/public/brand/) and were downloaded again that day from the same official sources as the table below. Each file's SHA-256 matches the prefix recorded there:
  - `microsoft-agent-framework.svg` ← `Microsoft Foundry Agent Framework - Color.svg`, `microsoft/agent-framework` at `dbfacbfc4a` (`3f78eaa2e1fd3c49`).
  - `microsoft-entra-id.svg` ← `Microsoft Entra ID color icon.svg`, Microsoft Entra architecture icons, Oct 2023 (`efd9f54562bfb78b`).
  - `azure-container-apps.svg` ← `Icons/other/02989-icon-service-Container-Apps-Environments.svg`, Azure architecture icons V25 (`3cf4ba9242e31496`).
  - `application-insights.svg` ← `Icons/devops/00012-icon-service-Application-Insights.svg`, same pack (`36c73dea8b1598fb`).
  - `microsoft-power-automate.svg` ← `Power Platform/PowerAutomate_scalable.svg`, Microsoft Power Platform icons (`2025db7bb3feec49`). On the slides it appears only as **not implemented** (dashed).
  - Same terms as the other Microsoft icons: unmodified, full product name next to the icon, never for MerlinOps or a non-Microsoft product. Microsoft Teams and Microsoft 365 Copilot have no official architecture icon, so the slides name them in text.

## Icons embedded in the architecture diagram

[`assets/diagrams/merlinops-stack.html`](../diagrams/merlinops-stack.html) and its PNG renders embed these icons as data URIs; the icon files themselves are not stored in this repository. All were downloaded on 2026-12-09 and used unmodified. The diagram was built with the [stack-diagram](https://github.com/caru-ini/stack-diagram) skill.

| Icon | Source file | SHA-256 prefix | Terms |
| --- | --- | --- | --- |
| Microsoft Agent Framework | `docs/assets/SVG/Microsoft Foundry Agent Framework - Color.svg` from [microsoft/agent-framework](https://github.com/microsoft/agent-framework) | `3f78eaa2e1fd3c49` | Microsoft trademark; identification only |
| Microsoft Entra ID | `Microsoft Entra ID color icon.svg` from the [Microsoft Entra architecture icons](https://learn.microsoft.com/en-us/entra/architecture/architecture-icons) pack (Oct 2023) | `efd9f54562bfb78b` | Microsoft icon terms (below) |
| Microsoft Power Automate | `Power Platform/PowerAutomate_scalable.svg` from the [Microsoft Power Platform icons](https://learn.microsoft.com/en-us/power-platform/guidance/icons) pack | `2025db7bb3feec49` | Microsoft icon terms (below) |
| Azure Container Apps | `Icons/other/02989-icon-service-Container-Apps-Environments.svg` from the [Azure architecture icons](https://learn.microsoft.com/en-us/azure/architecture/icons/) pack V25 | `3cf4ba9242e31496` | Microsoft icon terms (below) |
| Azure Container Registry | `Icons/containers/10105-icon-service-Container-Registries.svg`, same pack | `c134b0a442f203a7` | Microsoft icon terms (below) |
| Application Insights | `Icons/devops/00012-icon-service-Application-Insights.svg`, same pack | `36c73dea8b1598fb` | Microsoft icon terms (below) |
| Slidev | `logos/slidev.svg` from [gilbarbara/logos](https://github.com/gilbarbara/logos) | `6813bce3f9e07e98` | Mark owned by its holder |
| SQLite | `sqlite.svg` from [svgl](https://svgl.app) | `f58b28cbded13fcc` | Mark owned by its holder |
| GitHub Actions | `icons/githubactions/githubactions-original.svg` from [Devicon](https://github.com/devicons/devicon) | `3a2524052ccf301d` | Mark owned by its holder |

The diagram also reuses the repository's own `azure.svg`, `dotnet.svg`, `github.svg`, `terraform.svg`, `microsoft-mark.svg`, the Copilot Studio and Foundry icons above and the MerlinOps mascot. Generic pictograms (replay file, incident, connector, policy, outcomes, laptop, globe) come from [Lucide](https://lucide.dev) (ISC licence).

**Microsoft icon terms:** the Entra, Power Platform and Azure packs permit these icons in architectural diagrams, training materials or documentation only. Don't crop, flip, rotate, distort or recolour them; always show the full product name next to the icon; never use them to represent MerlinOps or any non-Microsoft product. Microsoft reserves all other rights.

**Not available as official icons:** Microsoft Teams (the [Microsoft 365 icon pack](https://learn.microsoft.com/microsoft-365/solutions/architecture-icons-templates) has generic content icons only, not the Teams product logo), GitHub Pages (no mark distinct from GitHub's) and YAML (a format with no official mark). They appear as text or Lucide pictograms.

## Conference artwork, speaker portraits and MVP badge

The files in [`slides/public/conference/`](../../slides/public/conference/) are published so the talk renders on GitHub Pages as presented. They are **excluded from the MIT licence** and remain the property of their owners:

- `official-cover.webp`, `official-sponsors.webp`, `official-content.webp`, `official-thanks.webp`: artwork exported unmodified from the NetCoreConf Barcelona 2026 speaker template (slides 1, 5, 3 and 6). © NetCoreConf; sponsor logos belong to their respective owners. The organiser's PowerPoint itself is never committed (`*.pptx` is git-ignored).
- `erika.webp`, `david.webp`: the speakers' own public profile photos, used with their consent for this talk only.
- `mvp-badge.png`: the unaltered Microsoft MVP badge from the MVP Program Brand Kit, shown only next to the names of the two MVP awardees as the MVP Logo Guide permits. Microsoft is a registered trademark of Microsoft Corporation in the United States and/or other countries.

Do not reuse these files outside this talk.

Do **not** redistribute the third-party trademarks under this repository's MIT grant. Avoid using the marks on third-party advertisements or implying certification.
