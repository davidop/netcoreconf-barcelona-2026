"""Offline tests for tools/inline_diagram_fonts.py (synthetic font files, no npm install)."""
from __future__ import annotations

import base64
from pathlib import Path
import re
import tempfile
import unittest

from tools.inline_diagram_fonts import inline_fonts, main

REPO = Path(__file__).resolve().parent.parent


def make_fontsource(root: Path) -> None:
    for package, weight, payload in (("poppins", "600", b"poppins-600"), ("open-sans", "400", b"open-sans-400")):
        files = root / package / "files"
        files.mkdir(parents=True, exist_ok=True)
        (files / f"{package}-latin-{weight}-normal.woff2").write_bytes(payload)


class InlineDiagramFontsTests(unittest.TestCase):
    def setUp(self) -> None:
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
        make_fontsource(self.root)

    def tearDown(self) -> None:
        self.tmp.cleanup()

    def test_replaces_font_tokens_and_keeps_icon_tokens(self) -> None:
        html = "a %%FONT_POPPINS_600%% b %%FONT_OPENSANS_400%% c %%ICON_azure%%"
        out = inline_fonts(html, self.root)
        self.assertIn(base64.b64encode(b"poppins-600").decode(), out)
        self.assertIn(base64.b64encode(b"open-sans-400").decode(), out)
        self.assertIn("%%ICON_azure%%", out)
        self.assertNotIn("%%FONT_", out)

    def test_unknown_family_fails(self) -> None:
        with self.assertRaises(ValueError):
            inline_fonts("%%FONT_GEIST_400%%", self.root)

    def test_missing_weight_fails(self) -> None:
        with self.assertRaises(FileNotFoundError):
            inline_fonts("%%FONT_POPPINS_900%%", self.root)

    def test_cli_writes_output_and_reports_errors(self) -> None:
        src, out = self.root / "src.html", self.root / "out.html"
        src.write_text("%%FONT_POPPINS_600%%", encoding="utf-8")
        self.assertEqual(main([str(src), str(out), "--fontsource", str(self.root)]), 0)
        self.assertEqual(out.read_text(encoding="utf-8"), base64.b64encode(b"poppins-600").decode())
        src.write_text("%%FONT_GEIST_400%%", encoding="utf-8")
        self.assertEqual(main([str(src), str(out), "--fontsource", str(self.root)]), 1)

    def test_diagram_source_uses_only_brand_font_tokens(self) -> None:
        source = (REPO / "assets" / "diagrams" / "merlinops-stack.src.html").read_text(encoding="utf-8")
        tokens = set(re.findall(r"%%FONT_[A-Za-z0-9_]+%%", source))
        self.assertTrue(tokens)
        for token in tokens:
            self.assertRegex(token, r"^%%FONT_(POPPINS|OPENSANS)_\d{3}%%$")


if __name__ == "__main__":
    unittest.main()
