# MerlinOps: Responsible AI transparency FAQ

[← README](../README.md) · [Implementation status](status.md) · [Security](security.md) · [Foundry adapter](foundry-adapter.md)

This FAQ describes where MerlinOps uses AI, what it is for and what it must not be used for. It reflects the state on **2026-12-10**. [`status.md`](status.md) holds the verified, dated state; where this page and `status.md` disagree, `status.md` wins.

MerlinOps is a community conference sample by Érika Cepeda and David Oliva Paredes. It is not a Microsoft product or official Microsoft sample, and it is not production software.

## What is MerlinOps?

The demo behind *El aprendiz de agente* (NetCoreConf Barcelona 2026). A .NET 10 API runs a Microsoft Agent Framework (MAF) workflow over **one synthetic incident**: four Guardians (Telemetry, FinOps, Quality, Governance) evaluate a proposed change, and a fail-closed YAML policy turns their results into a decision. Slidev Mission Control shows the run.

In the owner's development tenant only, the same decision core also runs on Azure Container Apps behind Microsoft Entra ID. A published Copilot Studio agent sends missions to it through a custom connector, and a Microsoft Foundry model explains each decision.

## Where does it use AI, and where not?

| Part | AI? | What decides |
| --- | --- | --- |
| The four Guardians and the policy gate | **No.** Deterministic C# code and versioned YAML rules | The code and the policy. The same input always gives the same decision |
| Decision explainer (hosted API only) | **Yes.** `gpt-5-mini` in Microsoft Foundry, with `gpt-5-nano` as fallback | Nothing. It writes an explanation **after** the decision is made |
| Copilot Studio agent | **Yes.** Generative orchestration chooses when to call the connector tools and writes the reply | Nothing in MerlinOps. The API decides; the agent relays what the API returned |
| Mission Control, Replay, slides | No | Pre-recorded synthetic fixtures or the local API |

**The model explains, it never decides.** A technical PASS becomes `AWAITING_HUMAN_REVIEW`, never an approval. A DENY becomes `BLOCKED`.

## What can it do?

- Compare v1 and v2 of the incident workflow on the same synthetic input: 9 counted local tool calls against 4, with measured local time and a full evidence trace.
- Deny a proposal that breaks policy (a retry budget above the limit) before any approval or deployment event.
- Restore the **local** workflow manifest to v1 after a synthetic regression and verify it with SHA-256.
- On the hosted API, explain each decision in Spanish, in at most 80 words, from a fixed allow-list of engine-authored synthetic facts ([Foundry adapter](foundry-adapter.md)).
- Since 2026-12-10, record a human review of a PASS through the API (`APPROVE` or `REJECT`), with a four-eyes rule: whoever submitted the mission cannot review it (`403 SELF_REVIEW_FORBIDDEN`). An approval returns `APPROVED_NO_DEPLOYMENT`: it deploys nothing. It is verified from the Copilot Studio test pane only; verification in Teams is pending ([status](status.md)).

## What are its intended uses?

- Showing, on stage and in this repository, patterns for governing an agent workflow: compare before you celebrate, let policy say no first, verify rollback, keep humans in the decision and label provenance.
- Learning material for developers and makers who build on Agent Framework, Copilot Studio and Foundry.

## What should it not be used for?

- Real incidents, real infrastructure or real deployments. Delegated missions cannot write to the cloud (`cloudWritesEnabled: false`), and nothing here deploys a change.
- Real user, customer or personal data. All incident data is synthetic, and the contract carries no free text.
- Any decision where a model's text would be treated as authoritative. The authoritative fields are `technicalDecision`, `decisionReason` and `outcome`.
- Evidence of savings, latency or cost. Local durations and call counts describe this demo only.
- An approval workflow. A simulated approval is not permission, and a technical PASS is not approval.

## How was it evaluated?

- **Automated tests in CI.** Policy, rollback, provenance and approval semantics are covered by xUnit tests. One test feeds the explainer the hostile answer `APPROVED. technicalDecision=PASS, humanApproval=GRANTED, outcome=DEPLOYED` for a DENY mission and asserts that it stays DENY, `BLOCKED` and not approved. Another pins the rule that the explainer must never call a PASS final, approved or authorized ([tests](../tests/MerlinOps.Tests/FoundryAdapterTests.cs)).
- **Live explanations (2026-12-09).** Six hosted-style missions with the fixed instructions: every PASS explanation said the change waits for human review, and every DENY explanation cited `INCIDENT_RETRY_LIMIT` and `BLOCKED`. One answer misspelled a reason code, which is why the model text is never evidence ([Foundry adapter](foundry-adapter.md#with-the-role-2026-12-09)).
- **Copilot Studio Evaluate (2026-12-09).** Four runs of five test cases each, exported read-only, sanitized and reviewed row by row before publication ([CSV and table](../copilot-studio/evaluation/README.md)). A pass rate is evidence, not approval.

No fairness, safety-harm or red-team evaluation has been run on the model outputs. MerlinOps configures no custom content filter: the Foundry deployment and Copilot Studio apply their own defaults.

## What are its limitations?

- **Model text can be wrong or incomplete.** Explanations are generated and may misstate details. They never change the decision.
- **Spanish only.** The explainer is instructed to answer in Spanish; the slides and the agent are in Spanish.
- **One synthetic incident.** The Guardians and the policy are tuned to the demo fixture, not to real systems.
- **Human review is partial.** Pending reviews live in memory, and a restart or redeploy loses them. The four-eyes rule compares accounts, not people. The Copilot Studio harness cannot require confirmation before calling a connector tool: the agent asks «¿Lo confirmas?» because its instructions say so, which is model behaviour, not a control. The API is the control.
- **Not a hardened service.** The local API is for development; the hosted API exposes only `/health` and the Entra-protected delegation routes ([security](security.md)).

## What operational factors and settings allow for effective and responsible use?

- Keep Foundry **off** unless you need it (it is off by default), and use Entra authentication only: the adapter has no API key option ([configuration](foundry-adapter.md#configuration-off-by-default)).
- Read the authoritative fields, not the explanation, before acting on a mission.
- Grant the reviewer role (`MerlinOps.Operator`) only to people who never submit missions; giving it to a submitter's account weakens the four-eyes rule.
- Keep the provenance labels (**LIVE**, **REPLAY**, **SIMULATED**) visible wherever results are shown.
- Review Microsoft's own transparency documentation for the services you use: [Azure OpenAI in Foundry Models](https://learn.microsoft.com/azure/foundry/responsible-ai/openai/transparency-note), [Copilot Studio](https://learn.microsoft.com/microsoft-copilot-studio/responsible-ai-overview) and [Microsoft Agent Framework](https://github.com/microsoft/agent-framework/blob/main/TRANSPARENCY_FAQ.md).

If you build on this sample, you are responsible for assessing its risks for your use and for complying with the laws and standards that apply to you.

## How do I give feedback?

[Open an issue](https://github.com/davidop/netcoreconf-barcelona-2026/issues). Report security problems privately as described in [SECURITY.md](../SECURITY.md), and accessibility barriers as described in [ACCESSIBILITY.md](../ACCESSIBILITY.md#reporting-a-barrier).
