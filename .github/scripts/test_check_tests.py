import unittest

from check_tests import problems

GOOD = {
    "app.sln": '"app.csproj" "app.Tests\\app.Tests.csproj"',
    "app.csproj": '<Compile Remove="app.Tests\\**" />',
    "app.Tests/app.Tests.csproj": '<PackageReference Include="xunit" />',
    ".github/scripts/check.py": "",
    ".github/scripts/test_check.py": "class Check(unittest.TestCase):",
}
BAD = [
    ("other.Tests/other.Tests.csproj", ""),
    ("app.Tests/app.Tests.csproj", '<PackageReference Include="NUnit" />'),
    ("app.Tests/app.Tests.csproj", '<Compile Remove="Slow.cs" />'),
    ("tools/check.py", ""),
    (".github/scripts/more/test_check.py", ""),
    (".github/scripts/test_check.py", "self.skipTest('later')"),
    (".github/scripts/check.py", "class Check(unittest.TestCase):"),
    (".github/scripts/untested.py", ""),
    ("tools/pp.Tests.csproj", ""),
    ("app.Tests/ATests.cs", '[InlineData(1, Skip = "later")]'),
    (".github/scripts/test_check.py", "class Check(unittest.TestCase):\n    def refuses_it(self):"),
    (".github/scripts/test_check.py", "class Check:\n    def test_it(self):"),
    (".github/scripts/test_check.py", "def test_it():"),
    (".github/scripts/test_check.py", "class Check(unittest.TestCase):\n    async def test_it(self):"),
    (".github/scripts/test_check.py", "class Check(unittest.TestCase):\n    class More(unittest.TestCase):"),
    (".github/scripts/test_check.py", "return self.skipTest('later')"),
    (".github/scripts/test_check.py", "if late: self.skipTest('later')"),
]


class CheckTests(unittest.TestCase):
    def test_passes_tests_that_run(self):
        self.assertEqual([], list(problems(GOOD)))

    def test_refuses_a_test_that_would_never_run(self):
        for path, text in BAD:
            with self.subTest(path=path, text=text):
                self.assertEqual([path], [found for found, _ in problems({**GOOD, path: text})])


if __name__ == "__main__":
    unittest.main()
