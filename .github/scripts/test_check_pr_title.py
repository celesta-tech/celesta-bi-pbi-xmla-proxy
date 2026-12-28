import os
import subprocess
import sys
import unittest
from unittest import mock

import check_pr_title

GOOD = [
    "docs(sdd): adopt a spec-driven delivery process (BI-813)",
    "fix: keep UTF-8 in column names (BI-1)",
    "feat(proxy)!: rename a response field (BI-1)",
]
DEPENDABOT = [
    "chore(deps): bump xunit from 2.6.6 to 2.9.0",
    "build(deps-dev): bump coverlet.collector from 6.0.0 to 6.0.2",
]
BAD = [
    "",
    "Adopt the process (BI-1)",
    "feature: adopt the process (BI-1)",
    "Feat: adopt the process (BI-1)",
    "feat(BI-1): adopt the process",
    "feat:adopt the process (BI-1)",
    "feat: adopt the process",
    "feat: adopt the process BI-1",
    "fix: read the body as (UTF-8)",
    "feat: adopt the process(BI-1)",
    "feat: adopt the process (BI-1) now",
    "feat: adopt (BI-1) the process (BI-2)",
    "chore(deps): bump xunit (BI-1) and more",
    "feat: adopt\nthe process (BI-1)",
]


class CheckPrTitle(unittest.TestCase):
    def test_passes_the_convention(self):
        for title in GOOD:
            with self.subTest(title):
                self.assertIsNone(check_pr_title.problem(title))

    def test_passes_a_title_without_a_key_from_dependabot_only(self):
        for title in DEPENDABOT:
            with self.subTest(title):
                self.assertIsNotNone(check_pr_title.problem(title))
                with mock.patch.dict(os.environ, AUTHOR="dependabot[bot]"):
                    self.assertIsNone(check_pr_title.problem(title))

    def test_refuses_anything_else(self):
        for title in BAD:
            with self.subTest(title):
                self.assertIsNotNone(check_pr_title.problem(title))

    def test_exit_code_follows_the_title_in_the_environment(self):
        for title, code in ((GOOD[0], 0), (BAD[1], 1), ("", 1)):
            with self.subTest(title):
                run = subprocess.run(
                    [sys.executable, check_pr_title.__file__],
                    env={**os.environ, "TITLE": title},
                    capture_output=True,
                    check=False,
                )
                self.assertEqual(code, run.returncode)


if __name__ == "__main__":
    unittest.main()
