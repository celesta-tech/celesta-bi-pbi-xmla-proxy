import unittest

from check_private_text import findings, published

# Each ~ is removed at run time, so this file passes the check it tests.
PRIVATE = {
    "an e-mail or service account address": ["ask first.last~@corp.io", "robot@some-proj~.iam.gserviceaccount.com"],
    "a GUID": [
        "tenant 1b4e28ba-2fa1-~11d2-883f-0016d3cca427",
        r"tenant:\n1b4e28ba-2fa1-~11d2-883f-0016d3cca427",
        r"tenant \u20141b4e28ba-2fa1-~11d2-883f-0016d3cca427",
    ],
    "a cloud hostname": ["https://proxy-abc.a.run~.app/x", "db1.database~.windows.net", "node~.internal"],
    "a cloud project ID": [
        "my app-prod-~123456 failed",
        "--project ~acme-prod",
        "projects/~acme-prod/locations",
        r"in:\nprojects/~acme-prod/locations",
    ],
    "a password or secret value": [
        "User ID=x;Pass~word=hunter22;",
        "client_~secret = 'abcd1234'",
        "x-pbi-client-secret~: abcd1234",
        '"clientSecret~": "abcdefgh"',
        r"{\"clientSecret~\": \"abcdefgh\"}",
        "PBI_CLIENT_SECRET~=abcdefgh",
        'headers["x-pbi-client-secret~"] = "abcdefgh"',
        "client-secret~: 'abcdefgh'",
        "DB_PASSWORD~=abcdefgh",
        "password~: abcd1234",
        '"password~": "abcdefgh"',
    ],
}
PUBLIC = [
    "user@example.com",
    "git@github.com:org/repo.git",
    "uses: actions/checkout@v4",
    "support@github.com",
    "00000000-0000-0000-0000-000000000000",
    "https://api.powerbi.com/x",
    "Password={clientSecret};",
    "Password=<secret>",
    "--project YOUR_PROJECT",
    "projects/<project>/x",
    "feat(proxy): retry a refused query (BI-1)",
    "europe-west2",
    "- `x-pbi-client-secret`: The client secret of the app",
    'detail: "x-pbi-client-secret header is required"',
    "x-pbi-client-secret: <value>",
    '"clientSecret": "YOUR_SECRET"',
    "PBI_CLIENT_SECRET=$SECRET",
    "clientSecret: options.Secret",
    "client-secret: ${{ secrets.NAME }}",
    "var dbPassword = builder.Password;",
    "var clientSecret = ReadHeader(context);",
    "clientSecret = clientSecret.Trim();",
    "password = options.Password;",
    'headers["x-pbi-client-secret"] = "client-secret"',
    'headers.Remove("x-pbi-client-secret");',
    "docker run -v $PWD:/src2",
    '"password": "Password is required"',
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
        log = "\0abc\nsubject\n\n\0\n\ndiff --git a/x b/x\n--- a/x\n+++ b/x\n@@ -1,2 +1,2 @@\n kept\n-gone\n+new"
        self.assertEqual(
            [("message of abc", "subject"), ("message of abc", ""), ("x", "x"), ("x", "new")], list(published(log))
        )

    def test_reads_a_message_to_its_end(self):
        self.assertIn(("message of abc", "last"), list(published("\0abc\ndiff --git a/x b/x\nlast\n\0\n")))

    def test_reads_an_added_line_to_its_end(self):
        for separator in "\f\u2028":
            self.assertIn(("commit", f"a{separator}b"), list(published(f"+a{separator}b\n")))

    def test_reads_the_new_name_of_a_renamed_file(self):
        self.assertEqual([("new", "new")], list(published("diff --git a/old b/new\nrename from old\nrename to new")))

    def test_reads_the_name_of_an_empty_file(self):
        header = "diff --git a/new b/new"
        self.assertEqual([(header, header)], list(published(header + "\nnew file mode 100644\nindex 0000000..e69de29")))

    def test_reads_the_name_of_a_file_a_merge_adds(self):
        header = "diff --cc new"
        log = header + "\nindex 0000000,0000000..e69de29\nnew file mode 100644"
        self.assertEqual([(header, header)], list(published(log)))

    def test_reads_utf_16(self):
        for encoding in ("utf-16-le", "utf-16-be"):
            text = PRIVATE["a GUID"][0].replace("~", "").encode(encoding).decode("utf-8", "replace")
            self.assertEqual([("f", "a GUID")], list(findings([("f", text)])))

    def test_ignores_guids_in_a_solution(self):
        self.assertEqual([], list(findings([("a.sln", PRIVATE["a GUID"][0].replace("~", ""))])))


if __name__ == "__main__":
    unittest.main()
