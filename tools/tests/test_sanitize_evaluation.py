import contextlib
import csv
import io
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
        stdout = contextlib.redirect_stdout(io.StringIO())
        stdout.__enter__()
        self.addCleanup(stdout.__exit__, None, None, None)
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


    def test_keeps_real_copilot_studio_export_columns_by_default(self):
        # Header layout of a real Copilot Studio evaluation export (2026-12); synthetic cell values.
        header = ["question", "expectedResponse", "actualResponse", "Créditos usados",
                  "testMethodType_1", "result_1", "passingScore_1", "explanation_1",
                  "testMethodType_2", "result_2", "passingScore_2", "explanation_2"]
        row = ["q", "", "a", "12", "GeneralQuality", "Pass", "", "e1", "CompareMeaning", "Fail", "70", "e2"]
        write_csv(self.src, header, [row], encoding="utf-8-sig")
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        kept = read_csv(self.dst)
        self.assertEqual(kept[0], [h for h in header if h != "Créditos usados"])
        self.assertEqual(kept[1], [v for v in row if v != "12"])

    def test_suffix_match_needs_digits_after_underscore(self):
        write_csv(self.src, ["question", "result_owner", "resultx"], [["q", "someone", "x"]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        self.assertEqual(read_csv(self.dst)[0], ["question"])

    def _refuses(self, value, header=("Question", "Actual response")):
        self.dst.unlink(missing_ok=True)
        write_csv(self.src, list(header), [["ok", value]])
        with contextlib.redirect_stderr(io.StringIO()) as err:
            code = module.main([str(self.src), str(self.dst)])
        self.assertNotEqual(code, 0, value)
        self.assertFalse(self.dst.exists(), value)
        return err.getvalue()

    def test_refuses_each_secret_format(self):
        samples = {
            "json_quoted_key": '{"client_secret": "abc"}',
            "password": "password: hunter2",
            "access_token": "access_token=abc",
            "refresh_token": "refresh_token : abc",
            "api_key": "api_key=abc",
            "api-key": "api-key: abc",
            "apikey": "apikey=abc",
            "secret": "secret = abc",
            "quoted_password": "\"password\":\"abc\"",
            "account_key": "AccountKey=abc==",
            "shared_access_key": "SharedAccessKey=abc",
            "basic_auth": "Authorization: Basic dXNlcjpwYXNz",
            "private_key": "-----BEGIN PRIVATE KEY-----",
            "rsa_private_key": "-----BEGIN RSA PRIVATE KEY-----",
            "encrypted_private_key": "-----BEGIN ENCRYPTED PRIVATE KEY-----",
            "pgp_private_key": "-----BEGIN PGP PRIVATE KEY BLOCK-----",
            "github_classic_token": "token ghp_" + "a" * 36,
            "github_oauth_token": "gho_" + "B1" * 18,
            "github_fine_grained_pat": "github_pat_" + "c" * 30,
            "openai_style_key": "key sk-" + "d" * 32,
            "openai_project_key": "sk-proj-" + "e" * 40,
            "sas_signature": "blob?sv=2024-01-01&sig=" + "f" * 20 + "%3D",
            "apim_subscription_key": "Ocp-Apim-Subscription-Key: 0123456789abcdef",
        }
        for name, value in samples.items():
            with self.subTest(name):
                self._refuses(value)

    def test_new_secret_formats_do_not_refuse_ordinary_spanish_text(self):
        text = "El riesgo es bajo: sk-8 es un nombre de nodo y la signatura no es sig=. Ver ghp_ en la guia."
        write_csv(self.src, ["Question", "Actual response"], [["q", text]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)

    def test_redacts_compact_guid_but_not_ordinary_words_or_numbers(self):
        write_csv(self.src, ["Question", "Actual response"],
                  [["q", "id 0123456789abcdef0123456789ABCDEF and 12345678901234567890123456789012 and deadbeef"]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        out = read_csv(self.dst)[1][1]
        self.assertNotIn("0123456789abcdef", out)
        self.assertIn("[REDACTED_GUID]", out)
        self.assertIn("deadbeef", out)

    def test_guid_and_email_inside_a_url_go_with_the_url(self):
        write_csv(self.src, ["Question", "Actual response"],
                  [["q", "https://x.example/u/a@b.com/11111111-2222-3333-4444-555555555555 end"]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        self.assertEqual(read_csv(self.dst)[1][1], "[REDACTED_URL] end")

    def test_secret_inside_url_or_jwt_like_string_is_still_refused(self):
        self._refuses("see https://x.example/p?password=abc")
        self._refuses("tok eyJhbGciOiJIUzI1NiJ9.abcdefghijk.abcdefghijk client_secret=zzz")

    def test_refusal_reports_location_but_not_the_secret(self):
        err = self._refuses("client_secret=SUPERSECRETVALUE")
        self.assertIn("column 1", err)
        self.assertIn("row 1", err)
        self.assertNotIn("SUPERSECRETVALUE", err)

    def test_only_kept_columns_are_scanned(self):
        # Behaviour pinned: columns outside the allow-list are dropped, never scanned.
        write_csv(self.src, ["Question", "Owner"], [["q", "password=abc"]])
        self.assertEqual(module.main([str(self.src), str(self.dst)]), 0)
        self.assertNotIn("password", self.dst.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
