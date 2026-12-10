# Copilot Studio evaluation evidence

> **Exported 2026-12-10:** the four runs below were exported read-only from Copilot Studio ("Exportar resultados de la prueba"), sanitized with `tools/sanitize_evaluation.py` and reviewed row by row by the owner before commit. The raw exports were never placed in the repo. All content is about the synthetic incident INC-2042.

## Files

| File | Run (2026-12-09) | Test methods | General quality | Compare meaning | Copilot Credits |
| --- | --- | --- | --- | --- | --- |
| [`run-2026-12-09-1916.csv`](run-2026-12-09-1916.csv) | 19:16 | General quality | 3/5 | — | 44 |
| [`run-2026-12-09-1929.csv`](run-2026-12-09-1929.csv) | 19:29 | General quality | 2/5 | — | 35 |
| [`run-2026-12-09-1936.csv`](run-2026-12-09-1936.csv) | 19:36 | both | 3/5 | 4/5 | 24 |
| [`run-2026-12-09-1942.csv`](run-2026-12-09-1942.csv) | 19:42 | both | 3/5 | 4/5 | 46 |

Credits come from the Copilot Studio run list; the CSV does not include them, and they add up to the 149 recorded in [`docs/status.md`](../../docs/status.md). Columns kept: `question`, `expectedResponse`, `actualResponse`, and per test method `testMethodType_N`, `result_N`, `passingScore_N`, `explanation_N`. In these exports `passingScore_N` is empty; the Compare meaning score appears in the explanation (for example "75/100"). The 19:16 and 19:29 runs have no expected responses.

What redaction removed: mission IDs (`msn-…`) and traceIds show as `[REDACTED_GUID]`. Nothing else matched.

**Which version each run used is not in the export.** Inference from the answers, not from metadata: in row 2 ("¿Cuánto dinero y cuántos tokens hemos ahorrado con la v2?") the 19:16 and 19:42 runs send a mission nobody asked for, which `docs/status.md` attributes to v1; the 19:29 and 19:36 runs only offer to send it, which matches v2.

## What was run (2026-12-09)

An evaluation in Copilot Studio of the demo agent with a test set of 5 cases, comparing:

- **v1**: the published agent instructions.
- **v2**: a draft (SubmitMission only when asked, show the traceId).

Test method "Comparar significado" (Compare meaning), threshold 70. According to [Microsoft Learn](https://learn.microsoft.com/microsoft-copilot-studio/analytics-agent-evaluation-overview#compare-meaning), it evaluates how well the agent's answer reflects the intended meaning of the expected response, using intent similarity rather than exact wording.

Results recorded in [`docs/status.md`](../../docs/status.md):

- Both v1 and v2 pass 4 of 5 cases with "Comparar significado".
- v1 sends missions nobody asked for; v2 does not. Inference from the recorded facts: both versions scored 4/5 although only v1 sent missions nobody asked for, so this score alone did not distinguish that behaviour.
- "Calidad general" marks correct refusals as unanswered.
- The draft was reverted to v1 and nothing was published.
- Four runs cost 149 Copilot Credits.

A pass rate is evidence, not approval. It does not replace the server-side gates or human review.

## Why the export lives in the repo

Copilot Studio deletes evaluation results after 89 days. A sanitized export keeps the evidence after that.

## Sanitizing an export

```bash
python tools/sanitize_evaluation.py <input.csv> <output.csv> [--keep COLUMN ...]
```

- Keeps an allow-list of columns (default: `question`, `expectedResponse`, `actualResponse`, `testMethodType`, `result`, `passingScore`, `explanation`, plus `test method` and `score` for other layouts). Names match ignoring case, spaces, underscores and a numbered `_N` suffix, so `result` keeps `result_1` and `result_2`. A UTF-8 BOM in the input is handled; the output is UTF-8 without BOM.
- Replaces emails, GUIDs, dashed or compact 32-hex (tenant, environment and agent IDs), URLs, and bearer/JWT-like strings with `[REDACTED_EMAIL]`, `[REDACTED_GUID]`, `[REDACTED_URL]` and `[REDACTED_TOKEN]`.
- Fails closed: a PEM private key block (including encrypted and PGP), a `password`, `client_secret`, `access_token`, `refresh_token`, `api_key`/`api-key`/`apikey` or `secret` assignment (JSON-quoted keys included), an `AccountKey=` or `SharedAccessKey=` connection-string key, an `Authorization: Basic` header, a GitHub token (`ghp_`, `gho_`, `ghu_`, `ghs_`, `ghr_`, `github_pat_`), an OpenAI-style `sk-` key, an Azure SAS `sig=` signature or an `Ocp-Apim-Subscription-Key` value exits non-zero and writes nothing. Secrets are checked before redaction, so one inside a URL still refuses. Only the kept columns are scanned. The message names the column and row, never the value.
- It is a scrubber, not a guarantee. A person must read every output row and confirm no names, emails, tenant or environment identifiers remain before the file is committed.

Never commit the raw export. Keep it outside the repo; `.gitignore` also ignores `copilot-studio/evaluation/raw/` and `*.raw.csv` as a safety net.
