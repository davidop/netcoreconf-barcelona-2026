# Copilot Studio evaluation evidence

> **Pending:** the CSV exports are pending the owner's read-only export from Copilot Studio. They will be added here after sanitization with `tools/sanitize_evaluation.py` and a human row-by-row review. Until then this folder holds only the tool's documentation; no results are included and none are inferred.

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

- Keeps an allow-list of columns (default: question, expected response, actual response, test method, result, score), matched case-insensitively. A UTF-8 BOM in the input is handled; the output is UTF-8 without BOM.
- Replaces emails, GUIDs, dashed or compact 32-hex (tenant, environment and agent IDs), URLs, and bearer/JWT-like strings with `[REDACTED_EMAIL]`, `[REDACTED_GUID]`, `[REDACTED_URL]` and `[REDACTED_TOKEN]`.
- Fails closed: a PEM private key block (including encrypted and PGP), a `password`, `client_secret`, `access_token`, `refresh_token`, `api_key`/`api-key`/`apikey` or `secret` assignment (JSON-quoted keys included), an `AccountKey=` or `SharedAccessKey=` connection-string key, or an `Authorization: Basic` header exits non-zero and writes nothing. Secrets are checked before redaction, so one inside a URL still refuses. Only the kept columns are scanned. The message names the column and row, never the value.
- It is a scrubber, not a guarantee. A person must read every output row and confirm no names, emails, tenant or environment identifiers remain before the file is committed.

Never commit the raw export. Keep it outside the repo.
