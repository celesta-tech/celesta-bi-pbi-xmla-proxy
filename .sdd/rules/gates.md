# Gates

The conventions a change follows, what stops a mistake, and how strong each thing is. This is the only list: a gate that
changes is changed here too.

---

## The conventions

CI checks what a machine can judge, and blocks. The agent checks the rest: `/implement` before it pushes, then the
`reviewer-agent` in each round, whose summary says how each of the five stands.

| Convention | The rule | What checks it | Locally |
|---|---|---|---|
| Commit messages | [The grammar](commit-convention.md#the-grammar) and the `Refs:` footer | The agent: it runs the title check on each subject and reads the rest. A pull request is squashed, so only its title reaches `master` as a subject | `git log --format=%B origin/master..HEAD`, read against the rule |
| Pull request title | [The same grammar](commit-convention.md#the-grammar), with the ticket's key | CI, `text`. Nobody may override it: edit the title and it runs again | `python .github/scripts/check_pr_title.py "<title>"` |
| Merge method | [Squash and merge](commit-convention.md#the-merge-method), with the title as the subject | A GitHub setting, which only a repository administrator changes, and the person who merges | `gh api repos/{owner}/{repo} --jq '{allow_squash_merge, allow_merge_commit, allow_rebase_merge, squash_merge_commit_title}'`, where the last is `PR_TITLE` |
| Code style | [Code style](dotnet.md#code-style) | CI, `tests`: the .NET formatter and analyzers, ruff for the scripts, actionlint for the workflows | [The commands](dotnet.md#code-style) |
| Test conventions | [Tests](dotnet.md#tests) | CI, `tests`, for a test that is skipped or would never run. The agent for what a test is worth | [The commands](dotnet.md#code-style), then the test read against the rule |

---

## The rule for an agent

**An agent never weakens, skips or works around a gate.** When one refuses, it fixes the cause, or it stops and asks. That
covers another spelling of a denied command, `--no-verify`, a lowered minimum, a deleted or loosened test, and a changed
check. A person takes the actions the gates keep from agents.

**A change to a gate is announced.** `.github/`, `.claude/settings.json`, this file: the pull request's description lists
the change under its own heading, and the reviewer calls it out. That warns and does not block
([the decision](../decisions/which-gates-block-which-warn-and-which-rest-on-a-person.md)).

---

## What blocks

Beside the conventions above:

| What could go wrong | What stops it | Where | When it fails | Who may override |
|---|---|---|---|---|
| A change breaks the proxy | The suite | `tests` | Fix the code. Never the assertion, unless the plan changes that behaviour | Nobody |
| A changed line or branch is untested, or the total goes under the recorded minimum | [The coverage gate](dotnet.md#the-coverage-gate) | `tests` | Add the test, or remove the code that cannot run | Nobody |
| Private text with a recognisable shape is published | [The private-text check](public-text.md#the-check) | The push hook, then `text` | Before the push, rewrite the commit. In `text`, the text is already public: treat it as leaked | Nobody: the text changes |
| A known kind of credential is pushed | GitHub's push protection | Setting | Remove it and rewrite the commit. If it was ever pushed, rotate it | A person, on GitHub |
| Code merges unreviewed, or changes after its review | One approving review, never the author's, dismissed by a later push | Setting | Ask for the review again | Nobody |
| `master` changes without a pull request | Its protection, and the local block | Setting, push hook, deny list | Push the ticket's branch and open a pull request | Nobody |
| A released version changes | Tags that cannot be moved or deleted, and immutable releases | Setting | Tag a new version | Nobody |
| An agent merges, approves, tags, releases, dispatches a workflow, changes a setting or runs `gcloud` | The local block | Deny list, and the push hook for tags | Stop, and hand the action to a person | A person does it themselves |

`tests` and `text` are the jobs in [the workflows](../../.github/workflows/). The admin rollout that follows the merge of
BI-813 sets or confirms every GitHub setting named here, with a read-only request for each: the two required checks and a
protection of `master` that holds for administrators too are part of it. A repository administrator does it, never an
agent.

## What warns

| What could go wrong | What points it out |
|---|---|
| A gate is weakened | The reviewer, and the pull request's description |
| A package the projects reference has a published advisory | A warning `dotnet test` prints in `tests`. Raise it to the person: the upgrade is its own ticket |

## What rests on a person

| What could go wrong | Who stops it |
|---|---|
| A customer's name, an incident's detail or an unusual ID is published | The reviewer, then the person who merges, reading against [the rule](public-text.md) |
| A merge carries what may not run in production | The person who merges |
| The wrong version is tagged, or deployed | The person who tags, and the person who deploys |

---

## The local blocks

They stop a mistake before it leaves the machine. They do not stop intent, and neither replaces a GitHub setting.

| Block | What it refuses | What gets past it |
|---|---|---|
| [The deny list](../../.claude/settings.json) | The usual spellings of the actions agents do not take | Another spelling, a script, a direct HTTP request. It loads only in a session started in this repository |
| [The push hook](../../.github/hooks/pre-push) | Private text, for everyone. In an agent's session, also `master`, a tag, a deletion and a forced push, however the push is spelled | `--no-verify`, and a clone where it is not switched on |

### Switching the push hook on

Once per clone. It serves every worktree of that clone, and changes nothing outside it. A Claude Code session started here
does it by itself.

```bash
# Use this repository's hooks in this clone
git config core.hooksPath .github/hooks
```

```bash
# Prints .github/hooks when it is on
git rev-parse --git-path hooks
```

---

## See Also

- [Public text](public-text.md) for what may never be published
- [.NET](dotnet.md) for running the coverage gate before a push
- [The handbook](../handbook.md#what-authorises-each-transition) for what each stage needs
