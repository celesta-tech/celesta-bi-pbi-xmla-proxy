"""The parts of the coverage gate that diff-cover does not give. See .sdd/rules/dotnet.md.

    python .github/scripts/check_coverage.py <coverlet's Cobertura report> <report to write>

Fails when the total, lines and branches together, is under .github/coverage-minimum, or when that minimum is lower
than master's. Writes a copy of the report for diff-cover, which reads lines only: in the copy, a line with a branch
not taken counts as not covered.
"""

import subprocess
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path

MINIMUM = ".github/coverage-minimum"


def total(report):
    """The covered percentage of the report's lines and branches together."""
    covered = int(report.get("lines-covered")) + int(report.get("branches-covered"))
    return 100 * covered / (int(report.get("lines-valid")) + int(report.get("branches-valid")))


def problems(percent, minimum, masters):
    """What fails the gate. `masters` is None until master has a minimum."""
    if masters is not None and minimum < masters:
        yield f"{MINIMUM} is {minimum}, lower than master's {masters}"
    if percent < minimum:
        yield f"the total coverage is {percent:.2f}%, under the minimum of {minimum}%"


def count_missed_branches(report):
    """Marks each line with a branch not taken as not covered."""
    for line in report.iter("line"):
        condition = line.get("condition-coverage")
        if condition and not condition.startswith("100%"):
            line.set("hits", "0")


def masters_minimum():
    def git(*arguments):
        command = ["git", *arguments]
        return subprocess.run(command, check=True, capture_output=True, text=True).stdout  # noqa: S603 - git, no shell

    return int(git("show", f"origin/master:{MINIMUM}")) if git("ls-tree", "origin/master", MINIMUM) else None


def main(source, target):
    report = ElementTree.fromstring(Path(source).read_bytes())  # noqa: S314 - coverlet's own report
    percent, minimum = total(report), int(Path(MINIMUM).read_text())
    count_missed_branches(report)
    Path(target).write_bytes(ElementTree.tostring(report))
    print(f"total coverage {percent:.2f}%, minimum {minimum}%")
    return "\n".join(problems(percent, minimum, masters_minimum()))


if __name__ == "__main__":
    sys.exit(main(*sys.argv[1:]) or 0)
