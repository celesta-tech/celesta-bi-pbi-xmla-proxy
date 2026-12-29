"""Fails on a test that would never run. See .sdd/rules/dotnet.md, Tests.

    python .github/scripts/check_tests.py

Reads the tracked projects, code and scripts. The linters see the rest: xunit's analyzers a skipped [Fact] or [Theory]
and a class the runner cannot use, ruff a skip decorator or another test framework.
"""

import re
import subprocess
import sys
from pathlib import Path, PurePosixPath

SCRIPTS = ".github/scripts"


def project_problems(name, text, solution):
    if not re.search(rf'["\\]{re.escape(name)}"', solution):
        yield "is not in the solution, so `dotnet test` never runs it"
    if re.search("NUnit|MSTest|TUnit", text):
        yield "brings another test framework: the suite is xunit's"
    if name.endswith(".Tests.csproj") and "<Compile Remove" in text:
        yield "leaves files out of the build, so their tests never run"


def script_problems(folder, name, text, files):
    if folder != SCRIPTS:
        yield f"is outside {SCRIPTS}, the one folder whose scripts are checked and tested"
    elif name.startswith("test_"):
        if re.search(r"^[^\"'\n]*\bself\.skipTest\(", text, re.MULTILINE):
            yield "skips a test"
        if re.search(r"^class \w+:|^(async )?def test|^    (class |async |def (?!test_|setUp|tearDown|_))", text, re.M):
            yield "holds a class or a function the runner never runs"
    elif re.search(r"\(.*TestCase\)", text):
        yield "holds tests, but the runner reads only test_*.py"
    elif f"{SCRIPTS}/test_{name}" not in files:
        yield f"has no test_{name} beside it"


def problems(files):
    """(path, what is wrong) for each tracked project, C# file and script. `files` maps a path to its text."""
    solution = "".join(text for path, text in files.items() if path.endswith(".sln"))
    for path, text in files.items():
        folder, name = str(PurePosixPath(path).parent), PurePosixPath(path).name
        if name.endswith(".csproj"):
            yield from ((path, problem) for problem in project_problems(name, text, solution))
        elif name.endswith(".cs") and re.search(r"\bSkip\s*=", text):
            yield path, "skips a test"
        elif name.endswith(".py"):
            yield from ((path, problem) for problem in script_problems(folder, name, text, files))


def main():
    listed = subprocess.run(
        ["git", "ls-files", "*.sln", "*.csproj", "*.cs", "*.py"],  # noqa: S607 - the runner's own git
        check=True,
        capture_output=True,
        text=True,
    ).stdout.split("\n")
    files = {path: Path(path).read_text(encoding="utf-8-sig") for path in listed if path}
    return "\n".join(f"{path} {problem}" for path, problem in problems(files))


if __name__ == "__main__":
    sys.exit(main() or 0)
