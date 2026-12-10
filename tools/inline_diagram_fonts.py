#!/usr/bin/env python3
"""Inline the brand fonts (DESIGN.md: Poppins, Open Sans) into a stack-diagram source.

Usage:
  python tools/inline_diagram_fonts.py SRC OUT [--fontsource DIR]

Replaces every %%FONT_<FAMILY>_<WEIGHT>%% token with the base64 of the matching
@fontsource Latin woff2, for example %%FONT_POPPINS_600%% with
DIR/poppins/files/poppins-latin-600-normal.woff2. DIR defaults to
slides/node_modules/@fontsource (run `npm ci` in slides/ first).

Run it before the stack-diagram skill's build.py, which inlines the %%ICON_*%%
tokens and fails on any token left unresolved. Unknown families and missing
font files fail here, so a typo never ships a diagram without its fonts.
"""
from __future__ import annotations

import base64
import re
import sys
from pathlib import Path

FAMILIES = {"POPPINS": "poppins", "OPENSANS": "open-sans"}
TOKEN = re.compile(r"%%FONT_([A-Z]+)_(\d{3})%%")
DEFAULT_FONTSOURCE = Path(__file__).resolve().parent.parent / "slides" / "node_modules" / "@fontsource"


def inline_fonts(html: str, fontsource: Path) -> str:
    def replace(match: re.Match[str]) -> str:
        family, weight = match.groups()
        package = FAMILIES.get(family)
        if package is None:
            raise ValueError(f"unknown font family in {match.group(0)}; known: {', '.join(sorted(FAMILIES))}")
        path = fontsource / package / "files" / f"{package}-latin-{weight}-normal.woff2"
        if not path.is_file():
            raise FileNotFoundError(f"{match.group(0)} needs {path}")
        return base64.b64encode(path.read_bytes()).decode("ascii")

    return TOKEN.sub(replace, html)


def main(argv: list[str]) -> int:
    args = list(argv)
    fontsource = DEFAULT_FONTSOURCE
    if "--fontsource" in args:
        i = args.index("--fontsource")
        fontsource = Path(args[i + 1])
        del args[i:i + 2]
    if len(args) != 2:
        print(__doc__)
        return 1
    src, out = Path(args[0]), Path(args[1])
    try:
        html = inline_fonts(src.read_text(encoding="utf-8"), fontsource)
    except (ValueError, FileNotFoundError) as error:
        print(f"error: {error}", file=sys.stderr)
        return 1
    out.write_text(html, encoding="utf-8", newline="\n")
    print(f"inlined fonts into {out}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
