# Coding assistants: GitHub Copilot, Claude Code and Codex (APM)

[← README](../README.md) · [Security](security.md)

This repository uses [APM, the Agent Package Manager](https://microsoft.github.io/apm/), so GitHub Copilot, Claude Code and Codex share **one** set of instructions, skills and MCP servers. ChatGPT is not an APM target; Codex is the OpenAI option.

## Source of truth

| Edit here | Generated for the assistants (do not edit by hand) |
| --- | --- |
| `.apm/instructions/*.instructions.md` | `AGENTS.md` (Copilot, Codex), `CLAUDE.md` (Claude Code, imports `AGENTS.md`), `.github/instructions/` (Copilot) |
| `.apm/skills/<name>/SKILL.md` | `.claude/skills/` (Claude Code), `.agents/skills/` (Copilot, Codex) |
| `.apm/agents/<name>.agent.md` | `.claude/agents/<name>.md` (Claude Code), `.github/agents/<name>.agent.md` (Copilot), `.codex/agents/<name>.toml` (Codex) |
| `apm.yml` → `dependencies.mcp` | `.mcp.json` (Claude Code, Copilot CLI), `.codex/config.toml` (Codex) |

CI job **Agent config (APM) in sync** fails if a generated file drifts from its `.apm/` source or from `apm.lock.yaml`.

## Setup

```powershell
uv tool install apm-cli==0.39.2   # or: pip install apm-cli==0.39.2
apm install                        # deploy skills and MCP config for the three assistants
```

After editing anything under `.apm/` or `apm.yml`:

```powershell
apm compile          # regenerate AGENTS.md / CLAUDE.md / .github/instructions
apm install          # redeploy skills and MCP servers, update apm.lock.yaml
apm audit            # hidden-Unicode and drift scan
```

## Review agents

Two read-only review agents run before a merge. Each reviews the change in a fresh context and reports findings. Neither fixes anything.

| Agent | Reviews | Source of truth |
| --- | --- | --- |
| `claim-auditor` | Real-state claims (LIVE, connected, deployed), unlabelled synthetic numbers, PASS described as approval, committed identifiers, speaker roles | `docs/status.md` and the evidence docs it links |
| `a11y-reviewer` | Semantics, names, keyboard and focus, contrast, non-colour cues, text alternatives, live regions, reduced motion. It also drafts the PR's accessibility section | `ACCESSIBILITY.md`, `docs/accessibility-audit.md`, WCAG 2.2 AA |

Both declare `tools: Read, Grep, Glob, Bash`, and their instructions limit Bash to read-only `git` and `gh` commands. Claude Code and Copilot keep that tool list. **Codex drops it:** `apm install` warns that the generated agents may inherit every MCP server of the session, including Azure and Copilot Studio. In Codex, the read-only rule exists only in the agent's instructions.

## MCP servers

Versions are pinned; `npx` never pulls an unreviewed latest.

| Server | Package / URL | Use | Sign-in |
| --- | --- | --- | --- |
| `copilot-studio` | `@microsoft/copilot-studio-mcp@1.0.4` | Author, test and publish the Copilot Studio agent | Interactive Microsoft sign-in and environment selection inside the server |
| `azure` | `@azure/mcp@3.0.0` (namespaces: foundryextensions, containerapps, group, subscription, role, monitor, applicationinsights, keyvault, pricing) | Inspect and manage the Foundry project and demo resources | Your `az login` session — **check the active tenant first** (`az account show`) |
| `microsoft-learn` | `https://learn.microsoft.com/api/mcp` | Official Microsoft documentation | None |

The cloud rules in `.apm/instructions/project.instructions.md` apply to every assistant: only the owner-designated development tenant, subscription and Copilot Studio environment; explicit owner confirmation for each resource creation, model deployment, publish or connection change; never commit tenant, subscription or environment identifiers.

## Confirmation prompts for cloud actions (Claude Code only)

`.claude/settings.json` holds `ask` permission rules, so Claude Code stops and asks before it runs a command that can change cloud state, even in auto mode and even when a user-level setting allows the command:

- Terraform: `apply`, `destroy`, `import`, `state rm|mv|push`, `force-unlock` (also with `-chdir=`).
- Azure CLI: write verbs such as `create`, `delete`, `update`, `set`, `add`, `remove`, `assign`, `reset`, `grant`, `admin-consent`, `deploy`, `start`, `stop`, `restart`, plus `az containerapp up`, `az acr build` and `az rest` with a `PUT`, `POST`, `PATCH` or `DELETE` method.
- `tools/deploy-merlinops-api.ps1`.

Rules cover both the Bash and PowerShell tools. Claude Code evaluates `deny`, then `ask`, then `allow`, and an `ask` rule matches any subcommand of a compound command, so a broad personal `allow` such as `Bash(terraform apply *)` still prompts here.

## Guard hook: Terraform state and generated files (Claude Code only)

`.claude/hooks/guard-files.mjs` runs before `Read`, `Grep`, `Edit`, `Write`, `MultiEdit` and `NotebookEdit` and denies:

- reading or editing `*.tfstate`, `*.tfstate.backup`, `*.tfvars` and `*.tfvars.json` (Git ignores them, but they sit on disk in `infra/` and can hold secrets and identifiers; `*.tfvars.example` stays readable);
- hand edits of files APM generates: `AGENTS.md`, `CLAUDE.md`, `.mcp.json`, `.codex/config.toml`, `apm.lock.yaml`, `.claude/skills/`, `.agents/skills/`, `.github/instructions/`. The message points to the `.apm/` source. Reading them is allowed.

For Bash and PowerShell, `ask` rules in `.claude/settings.json` cover commands that name a `.tfstate` or `.tfvars` file (an `.example` file prompts too), `terraform state pull` and `terraform show -json`. They are rules, not part of the hook, so shell calls do not start Node. `apm compile` and `apm install` still write the generated files.

The hook needs Node (already required for Slidev and the MCP servers) and adds one Node start, about 0.2–0.5 s on Windows, to each matched tool call. If its input cannot be parsed it reports a non-blocking error and the call continues. Tests: `node --test .claude/hooks/guard-files.test.mjs` (CI job `claude-hooks`).

Limits: `.claude/settings.json` and the hook are not generated by APM and affect Claude Code only; GitHub Copilot and Codex still rely on the written rules. Pattern matching is a guardrail, not a security boundary: a command phrased differently, a shell write to a generated file, or a write through an MCP tool (Azure MCP, Copilot Studio MCP) is not caught; the CI drift check still catches generated-file edits. The prompt is a backstop: the owner still confirms each specific action as the cloud rules describe.
