import unittest

from check_private_text import findings, published

# Each ~ is removed at run time, so this file passes the check it tests.
PRIVATE = {
    "an e-mail or service account address": ["ask first.last~@corp.io", "robot@some-proj~.iam.gserviceaccount.com"],
    "a GUID": ["tenant 1b4e28ba-2fa1-~11d2-883f-0016d3cca427"],
    "a cloud hostname": ["https://proxy-abc.a.run~.app/x", "db1.database~.windows.net", "node~.internal"],
    "a cloud project ID": ["my app-prod-~123456 failed", "--project ~acme-prod", "projects/~acme-prod/locations"],
    "a password or secret value": ["User ID=x;Pass~word=hunter22;", "client_~secret = 'abcd1234'"],
}
PUBLIC = [
    "user@example.com", "git@github.com:org/repo.git", "uses: actions/checkout@v4", "support@github.com",
    "00000000-0000-0000-0000-000000000000", "https://api.powerbi.com/x", "Password={clientSecret};", "Password=<secret>",
    "--project YOUR_PROJECT", "projects/<project>/x", "feat(proxy): retry a refused query (BI-1)", "europe-west2",
]


class CheckPrivateText(unittest.TestCase):
    def test_refuses_each_shape(self):
        for kind, texts in PRIVATE.items():
            for text in (text.replace("~", "") for text in texts):
                with self.subTest(text):
                    self.assertIn(("f", kind), list(findings([("f", text)])))

    def test_passes_placeholders_and_public_names(self):
        for text in PUBLIC:
            with self.subTest(text):
                self.assertEqual([], list(findings([("f", text)])))

    def test_reads_messages_and_added_lines_only(self):
        log = "\0abc\nsubject\n\ndiff --git a/x b/x\n--- a/x\n+++ b/x\n@@ -1,2 +1,2 @@\n kept\n-gone\n+new"
        self.assertEqual(
            [("message of abc", "subject"), ("message of abc", ""), ("x", "x"), ("x", "new")], list(published(log)))

    def test_ignores_guids_in_a_solution(self):
        self.assertEqual([], list(findings([("a.sln", PRIVATE["a GUID"][0].replace("~", ""))])))


if __name__ == "__main__":
    unittest.main()
