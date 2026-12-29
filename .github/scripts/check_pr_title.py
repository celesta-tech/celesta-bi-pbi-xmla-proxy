"""Checks that a pull request title follows .sdd/rules/commit-convention.md: `type(scope): description (BI-n)`.

A squash merge makes the title the only commit on master, and the key at its end says which ticket it delivers.
A Dependabot title has no key, because automation opens it and it delivers no ticket.

    python .github/scripts/check_pr_title.py "feat(proxy): name the failed query in the response (BI-813)"

CI passes the title in the TITLE environment variable instead, and who opened the pull request in AUTHOR: anyone can
write a title, and an expression inside a run block would execute it.
"""

import os
import re
import sys

TYPES = "feat|fix|perf|refactor|revert|docs|test|build|ci|chore"
SUBJECT = re.compile(rf"({TYPES})(\([a-z0-9-]+\))?!?: \S.*")
KEY = re.compile(r"\(BI-[0-9]+\)")
DEPENDABOT = re.compile(r"(build|chore|ci)\(deps(-dev)?\): bump .+")


def problem(title):
    """What is wrong with the title, or None."""
    keys = KEY.findall(title)
    if os.environ.get("AUTHOR") == "dependabot[bot]" and DEPENDABOT.fullmatch(title) and not keys:
        return None
    if not SUBJECT.fullmatch(title):
        return f"the title does not read `type(scope): description (BI-n)`, with type one of {TYPES}"
    if len(keys) != 1 or not title.endswith(f" {keys[0]}"):
        return "the title does not end with the one ticket it delivers, as (BI-n)"
    return None


if __name__ == "__main__":
    found = problem(sys.argv[1] if len(sys.argv) > 1 else os.environ.get("TITLE", ""))
    if found:
        sys.exit(f"{found}. See .sdd/rules/commit-convention.md")
