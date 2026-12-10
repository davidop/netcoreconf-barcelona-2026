import csv
import importlib.util
import tempfile
import unittest
from pathlib import Path

module_path = Path(__file__).resolve().parents[1] / "sanitize_evaluation.py"
spec = importlib.util.spec_from_file_location("sanitize_evaluation", module_path)
assert spec and spec.loader
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def write_csv(path, header, rows, encoding="utf-8"):
    with open(path, "w", newline="", encoding=encoding) as handle:
        writer = csv.writer(handle)
        writer.writerow(header)
        writer.writerows(rows)


def read_csv(path):
    with open(path, newline="", encoding="utf-8") as handle:
        return list(csv.reader(handle))


class SanitizeEvaluationTests(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.dir = Path(self._tmp.name)
        self.src = self.dir / "in.csv"
        self.dst = self.dir / "out.csv"

    def test_drops_unknown_columns(self):
        write_csv(self.src, ["Question", "Owner", "Result"], [["q1", "someone", "Pass"]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        rows = read_csv(self.dst)
        self.assertEqual(rows[0], ["Question", "Result"])
        self.assertNotIn("someone", self.dst.read_text(encoding="utf-8"))

    def test_redacts_email_guid_url_and_jwt(self):
        text = (
            "mail a@b.com id 11111111-2222-3333-4444-555555555555 "
            "see https://x.example/path?a=1 tok eyJhbGciOiJIUzI1NiJ9.abcdefghijk.abcdefghijk "
            "Bearer abcdefghijklmnop"
        )
        write_csv(self.src, ["Question", "Actual response"], [["q", text]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        out = self.dst.read_text(encoding="utf-8")
        for leaked in ("a@b.com", "11111111-2222", "x.example", "eyJhbGci", "abcdefghijklmnop"):
            self.assertNotIn(leaked, out)
        for marker in ("[REDACTED_EMAIL]", "[REDACTED_GUID]", "[REDACTED_URL]", "[REDACTED_TOKEN]"):
            self.assertIn(marker, out)

    def test_fails_closed_on_critical_secret_and_writes_nothing(self):
        write_csv(self.src, ["Question", "Actual response"], [["ok", "fine"], ["q", "client_secret=abc123"]])
        self.assertNotEqual(module.main([str(self.src), str(self.dst)]), 0)
        self.assertFalse(self.dst.exists())

    def test_header_match_is_case_insensitive(self):
        write_csv(self.src, ["QUESTION", "Test Method", "SCORE"], [["q", "m", "80"]], encoding="utf-8-sig")
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        self.assertEqual(read_csv(self.dst)[0], ["QUESTION", "Test Method", "SCORE"])
        self.assertFalse(self.dst.read_bytes().startswith(b"\xef\xbb\xbf"))


if __name__ == "__main__":
    unittest.main()
