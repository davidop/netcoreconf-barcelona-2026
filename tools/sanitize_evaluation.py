#!/usr/bin/env python3
"""Sanitize a Copilot Studio evaluation CSV export for human review. Never auto-publish.

Allow-list of columns, regex redaction of emails, GUIDs, URLs and bearer/JWT-like
strings, and fail-closed on critical secret patterns. This is a scrubber, NOT a
guarantee of de-identification: a person must read every output row before commit.

Usage: python tools/sanitize_evaluation.py <input.csv> <output.csv> [--keep COLUMN ...]
"""
from __future__ import annotations

import argparse
import csv
import re
import sys
from pathlib import Path

# Matched after normalize(): the real Copilot Studio export (2026-12) uses camelCase names with a
# numbered suffix per test method (testMethodType_1, result_2, ...); the spaced names are kept for
# other export layouts.
DEFAULT_KEEP = (
    "question", "expectedResponse", "actualResponse",
    "testMethodType", "result", "passingScore", "explanation",
    "test method", "score",
)
# Order matters: URLs first so embedded GUIDs/emails go with them; bearer before JWT.
PATTERNS = (
    (re.compile(r"(?i)\bhttps?://[^\s\"'<>)]+"), "[REDACTED_URL]"),
    (re.compile(r"(?i)\bbearer\s+[A-Za-z0-9._~+/=-]{10,}"), "[REDACTED_TOKEN]"),
    (re.compile(r"\beyJ[A-Za-z0-9._-]{10,}"), "[REDACTED_TOKEN]"),
    (re.compile(r"(?i)\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b"), "[REDACTED_EMAIL]"),
    (re.compile(r"(?i)\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b"), "[REDACTED_GUID]"),
    (re.compile(r"(?i)\b[0-9a-f]{32}\b"), "[REDACTED_GUID]"),
)
# Checked BEFORE redaction, on the raw cell, so a secret inside a URL or JWT-like string still refuses.
CRITICAL = re.compile(
    r"(?is)-----BEGIN [A-Z ]*PRIVATE KEY(?: BLOCK)?-----|"
    r"[\"']?(?:password|client_secret|access_token|refresh_token|api[_-]?key|secret)[\"']?\s*[:=]\s*\S+|"
    r"\b(?:AccountKey|SharedAccessKey)\s*=|"
    r"\bAuthorization:\s*Basic\s+\S+|"
    r"\bgh[pousr]_[A-Za-z0-9]{36}\b|\bgithub_pat_[A-Za-z0-9_]{22,}|"  # GitHub tokens
    r"\bsk-(?:proj-)?[A-Za-z0-9_-]{20,}|"  # OpenAI-style keys
    r"[?&]sig=[A-Za-z0-9%+/=]{10,}|"  # Azure SAS signature
    r"\bOcp-Apim-Subscription-Key\s*[:=]\s*\S+"
)


def normalize(name: str) -> str:
    """Case-, space- and underscore-insensitive column name, without a trailing _<digits> suffix."""
    name = re.sub(r"_\d+$", "", name.strip().lower())
    return re.sub(r"[\s_-]+", "", name)


class SanitizationError(ValueError):
    """Input is unsafe; refuse to write anything."""


def redact(text: str) -> str:
    for pattern, replacement in PATTERNS:
        text = pattern.sub(replacement, text)
    return text


def sanitize(input_path: Path, keep: tuple[str, ...]) -> list[list[str]]:
    wanted = {normalize(name) for name in keep}
    # utf-8-sig strips a BOM when present and is a no-op otherwise.
    with input_path.open(newline="", encoding="utf-8-sig") as handle:
        reader = csv.reader(handle)
        header = next(reader, None)
        if header is None:
            raise SanitizationError("Empty input file")
        indexes = [i for i, name in enumerate(header) if normalize(name) in wanted]
        if not indexes:
            raise SanitizationError("No allow-listed columns found in header")
        output = [[header[i] for i in indexes]]
        for row_number, row in enumerate(reader, 1):
            cells = []
            for i in indexes:
                value = row[i] if i < len(row) else ""
                if CRITICAL.search(value):
                    # Report the location only, never the value.
                    raise SanitizationError(
                        f"Critical pattern in column {i} ({header[i]!r}), data row {row_number}"
                    )
                cells.append(redact(value))
            output.append(cells)
    return output


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path, help="Local CSV exported from Copilot Studio")
    parser.add_argument("output", type=Path, help="Sanitized CSV for HUMAN review before commit")
    parser.add_argument("--keep", nargs="+", default=list(DEFAULT_KEEP), metavar="COLUMN",
                        help="Allow-listed column names (case, spaces, underscores and a _<n> suffix ignored)")
    args = parser.parse_args(argv)
    try:
        rows = sanitize(args.input, tuple(args.keep))
    except SanitizationError as error:
        print(f"REFUSED: {error}. Nothing written.", file=sys.stderr)
        return 1
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("w", newline="", encoding="utf-8") as handle:
        csv.writer(handle).writerows(rows)
    print("Sanitized CSV written for HUMAN row-by-row review. Do NOT commit it unread.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
