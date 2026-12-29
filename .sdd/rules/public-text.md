# Public text

Anyone can read this repository, its pull requests and its whole history. A deleted line stays in the history. This rule
outranks every other one.

---

## What is never written here

In a file, a commit message, a branch name, a pull request or a review comment:

- a secret: a password, a client secret, a token, a connection string that holds one
- a project ID, an account or a hostname
- a customer's name, or anything taken from a customer's data
- an incident's details
- how a private repository works, or a value it deploys, such as a timeout, beyond what this repository's public files
  already say
- that a security defect exists, or how it could be used, until its fix is live ([a security fix](#a-security-fix))
- anything else that should be private

**It goes in Jira**, and the text here says what a reader needs without it: "read in the calling repository", never what
that repository does. A GitHub user name is public, and is not an account in this sense.

**The approving review is published here too**, whoever or whatever writes it, and its author may have read private
repositories and the ticket. It names no other repository, nothing of the ticket beyond its key, and no private name. A
concern that needs one is written in general terms, and the detail goes to the ticket.

Use a placeholder where an example needs one: `user@example.com`, `YOUR_PROJECT`, a GUID of zeros.

> [!CAUTION]
> **A pushed secret is a leaked secret**
>
> It is rotated, not only deleted. Say so to the person at once.

---

## A security fix

**A security fix is a normal pull request with neutral wording and its tests.** Before its first push, the change in the
deploying repository is prepared, so the merge, the release, the version update and the deployment follow on the day the
review ends. The details stay in Jira until it is live.

The first push makes the fix public, and a merge deploys nothing, so that gap has to be short.

| Ready before the first push | Waits for the release |
|---|---|
| The deploying repository's change, written and reviewed but for the version, and who releases and deploys | The version it points at, which exists only once the tag is published |

- **Neutral wording says what the code now does**, never what could be exploited: in the plan, the title, the commits, the
  description, the test names, the comments and the review replies.
- **It keeps every gate.** It starts with a test that fails without the fix, and its changed lines are covered. That the test
  failed, and why it matters, is said in Jira.
- **A person releases and deploys**, never an agent. A person also says that the deploying repository's change is
  prepared, before the first push.
- **A defect found on the way to something else** is told to the person, for Jira. No test, comment or text here shows it
  before its own fix does.

---

## Where it is checked

| Where | What is checked | On a finding |
|---|---|---|
| `/plan`, before the plan is pushed | The plan | Rewritten before any push |
| `/implement`, before each push, and before it opens or edits the pull request or posts a comment | The diff, the commit messages and the text about to be posted, read against this rule and passed through the check | Fixed first. When it is already in an unpushed commit, that commit is rewritten |
| The push hook | The shapes, in the commits and their messages | The push is refused |
| The `text` job | The shapes, there and in the title and the description | A red check. The text is already public, so it is treated as leaked |
| The `reviewer-agent`, each round | Everything the pull request publishes, read against this rule | Blocking. The comment names the place and the kind, and never quotes the text |

## The check

[The script](../../.github/scripts/check_private_text.py) knows shapes, not meaning: an e-mail or service account address,
a GUID, a cloud provider's hostname, a cloud project ID in its usual forms, and a password or client secret given a
value after `:` or `=`, in the usual spellings of its name. It reads every message, added line and new file name of the
commits a push would publish, so a line that a later commit removes still counts. **A name, an incident or an ID that
reads as ordinary words gets past it**: only a reader stops those. It does not read a commit author's address or the
message of an annotated tag.

It has no list of exceptions, because that would be a way around it. When it refuses harmless text, use a placeholder.

```bash
# The commits a push would publish, as the push hook checks them
python .github/scripts/check_private_text.py --range HEAD --not --remotes
```

```bash
# Any other text, such as a pull request's description
python .github/scripts/check_private_text.py < <file>
```

---

## See Also

- [The gates](gates.md) for how strong each check is
- [The decision](../decisions/nothing-private-is-written-here.md) for why the repository stays public
