"""Refuse text with a private shape: in the commits a push would publish, or on standard input.

Usage: check_private_text.py --range <git log arguments>   added lines and commit messages
       check_private_text.py < text                         any other text, such as a pull request's
"""

import re
import subprocess
import sys

SHAPES = {
    "an e-mail or service account address": r"[\w.+-]+@(?!(?:[a-z0-9-]+\.)*(?:example\.(?:com|org|net)|github\.com)\b)(?:[a-z0-9-]+\.)+[a-z]{2,}\b",
    "a GUID": r"\b(?!0{8}-)[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}\b",
    "a cloud hostname": r"\b[a-z0-9-]+\.(?:[a-z0-9-]+\.)*(?:run\.app|cloudfunctions\.net|appspot\.com|amazonaws\.com"
    r"|azurewebsites\.net|(?:core|database|vault)\.(?:windows|azure)\.net|atlassian\.net|internal)\b",
    "a cloud project ID": r"\bprojects/(?![<{$]|your|my-)[a-z][a-z0-9-]{5,29}\b|--project[= ](?![<{$]|your|my-)[a-z][a-z0-9-]{5,29}\b"
    r"|\b[a-z][a-z0-9]*(?:-[a-z0-9]+)*-\d{6}\b",
    "a password or secret value": r"\b(?:password|pwd|client_?secret)(?:=[\"']?|\s*=\s*[\"'])(?![<{$\"'])[^\s;\"']{4,}"
    # Any other spelling of the name, after : or =. The lookahead tells a value from prose and from the name of a
    # variable: quotes around one word, = right before it, or a digit or symbol in it.
    r"|(?:password|passwd|(?<!\$)pwd|client[-_ ]?secret)[\\\"'`\]]*"
    r"(?:=(?!=)|\s*[:=]\s*(?=\\?[\"'][^\s\"']+[\"']|[^\s\"';]*[\d~@#%^]))"
    r"[\\\"']*(?![<{$*=]|your[-_]|(?:x-pbi-)?client-secret[\"'])[^\s;\"'\\]{4,}",
}

# A NUL opens each message and stands alone on the line after it: a message cannot hold one.
FORMAT = "%x00%h%n%B%n%x00"


def findings(lines):
    """(place, kind) of each line that has a private shape. The text itself is never returned."""
    for place, line in lines:
        line = line.replace("\0", "")  # UTF-16 text, read as UTF-8, has one beside each letter
        # In a JSON payload an escape such as \n touches the next word, so the text between escapes is read too.
        texts = {line, *re.split(r"\\(?:[bfnrt]|u[0-9a-fA-F]{4})", line)}
        for kind, shape in SHAPES.items():
            # A solution file names its projects by GUIDs that mean nothing outside it.
            if kind == "a GUID" and place.split(":")[0].endswith(".sln"):
                continue
            if any(re.search(shape, text, re.IGNORECASE) for text in texts):
                yield place, kind


def published(log):
    """(place, line) of each message line, new file name and added line of `git log -p --cc --format=FORMAT`."""
    place = "commit"
    in_message = False
    for line in log.split("\n"):
        if line.startswith("\0"):
            place, in_message = f"message of {line[1:]}", line != "\0"
        elif in_message:
            yield place, line
        elif line.startswith("diff --"):
            header = line
        elif line.startswith("new file mode "):  # an empty file has no +++ line
            yield header, header
        elif line.startswith("rename to "):
            place = line[10:]
            yield place, place
        elif line.startswith("+++ "):
            place = line[4:].removeprefix("b/")
            yield place, place
        elif line.startswith("+"):
            yield place, line[1:]


def main(arguments):
    if arguments[:1] == ["--range"]:
        command = ["git", "log", "-p", "--cc", "--no-color", "--no-ext-diff", "--text", f"--format={FORMAT}"]
        log = subprocess.run(  # noqa: S603 - git, no shell
            [*command, *arguments[1:]],
            check=True,
            capture_output=True,
        ).stdout.decode("utf-8", "replace")
        lines = published(log)
    else:
        lines = (("text", line) for line in sys.stdin.buffer.read().decode("utf-8", "replace").splitlines())
    found = sorted(set(findings(lines)))
    for place, kind in found:
        print(f"{place}: {kind}", file=sys.stderr)
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
