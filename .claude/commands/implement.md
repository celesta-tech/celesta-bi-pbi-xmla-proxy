---
description: "Build an approved plan: implement the increments, verify them, update the documentation they made stale, prepare a reviewable pull request, have it reviewed in rounds, file the plan, and offer it for the approving review."
argument-hint: "[TICKET-KEY]"
allowed-tools: Bash, Read, Write, Edit, Glob, Grep, Agent, SendMessage, AskUserQuestion, EnterWorktree, Jira MCP
---

Implement the approved plan for `$ARGUMENTS`.

You perform the work. The engineer stays accountable for direction, safety and technical quality, so stop where the plan
says to stop and report what you actually did.

[The gates](../../.sdd/rules/gates.md) say what stops a mistake here. Never weaken, skip or work around one: fix the
cause, or stop and ask. Merging, approving, tagging, releasing and changing a setting are a person's.

## 0. Preflight

```bash
# The process, the push hook and the GitHub CLI
ls .sdd/rules/ .sdd/decisions/ .sdd/plans/ && git rev-parse --git-path hooks && gh auth status
```

In a session rooted in another repository, find the ticket's worktree first (step 1) and run this there.

- `.sdd/` is absent: **stop**. There is nothing to implement against.
- The hooks path is not `.github/hooks`: **stop**, and ask the person to run the command in [the
  gates](../../.sdd/rules/gates.md#switching-the-push-hook-on). Without it, nothing checks private text before a push.
- The GitHub CLI is missing or unauthenticated: **stop**, and ask the person to run `gh auth login`. Never ask for a
  token.

## 1. Find the plan

Resolve the ticket key from `$ARGUMENTS`, or from the current branch.

**Work in the plan's worktree**, `.claude/worktrees/<TICKET>` under the main folder ([the
rule](../../.sdd/rules/commit-convention.md#the-ticket-branch-and-its-worktree)). Find it with `git worktree list`,
and enter it with `EnterWorktree`, passing its absolute `path`, or work there by absolute path in a session rooted in
another repository. When there is none, **stop**: "No worktree for `<TICKET>`. Run `/plan <TICKET>` first."

When its branch's pull request has merged, this one delivers more of the ticket and `.sdd/plans/` there holds no
plan for it, say so and, on the developer's yes, cut the branch again there:
`git fetch origin master && git switch -C <TICKET> origin/master`. Then `git mv` the plan back from `.sdd/released-plans/`
in the first commit. When `.sdd/plans/` holds one, the branch was already cut again: carry on there and move nothing,
because a second cut would drop the new plan's commits and the old plan would replace it.

Read the plan at `.sdd/plans/<TICKET>-<title>.md`. When there is none, **stop** and point at `/plan`. Read what was agreed
from its Agreement, not from Jira: a ticket edited since the approval has not been through the confirmations.

## 2. Check the gate

Read the recorded path and the issue type, then check what [the authorisation
matrix](../../.sdd/handbook.md#authorisation) requires for that combination, and nothing beyond it. On a Task, Product
alignment is not missing: it is not asked for. A plan that records no path is treated as `normal`. No path is
satisfied while a question is unticked.

If something required is absent, **stop** and print exactly what:

```
✗ This plan is not authorised for implementation.

  Product-alignment:    <present, MISSING, or "not required for a Task">
  Technical-readiness:  <present, or MISSING>
  Open questions:       <n> still unticked
```

Never fill in a confirmation, and never tick a box, on anyone's behalf.

Once it passes, move the ticket to Implementing and assign it, as [the
handbook](../../.sdd/handbook.md#the-tickets-status-follows-the-stage) says. Without a Jira connector, say so and
carry on.

## 3. Confirm the ground

Read `.sdd/rules/` in full, `.sdd/glossary.md` and `.sdd/decisions/README.md`, and any record this change touches.
Then the plan's **Files touched** and **Documentation impact**: those are your targets.

If the branch does not carry the ticket's key, or the working tree has changes other than the plan, ask the developer with
`AskUserQuestion` whether to continue or stop. Decide neither yourself.

## 4. Implement, increment by increment

Work through the plan's increments in order. Commit each one when it is done, following
[the commit convention](../../.sdd/rules/commit-convention.md).

**Stop at each increment boundary** on the normal and high paths: report what changed and what is next, then continue.
On the high path, stop before the increment that carries the risk and say what you are about to do. The small path is
a single increment.

- Follow the patterns in the code you touch, and the rules where they disagree.
- Add nothing the plan does not call for: no extra abstraction, no opportunistic refactor, no speculative setting.
- Do not start an increment that depends on discovery which has not come back.
- **Run nothing live the plan did not name**, and what it names only with the person's yes
  ([live run](../../.sdd/glossary.md#live-run)).
- Delegate a class's new coverage to [`test-writer`](../agents/test-writer.md), and a read-only question to
  [`repo-explorer`](../agents/repo-explorer.md) or [`claim-checker`](../agents/claim-checker.md). Write a few tests
  yourself: an agent first rebuilds the context you already hold.

### When reality contradicts the plan

| What you found | Do this |
|---|---|
| A local detail differs, and the behaviour is unchanged | **Continue.** Note it for the report |
| A technical safety or feasibility problem, a gate that cannot be met, a live run the plan did not name | **Stop and say so.** The engineer decides |
| Something that changes behaviour, scope, a guardrail or a major trade-off | **Stop.** This returns to the ticket and the plan, and needs reconfirmation |
| A defect with a security consequence that the plan is not about | **Stop.** Tell the person, for Jira. Write nothing about it here, in a test, a commit or a comment. Its fix follows [its own rule](../../.sdd/rules/public-text.md#a-security-fix) |

When you stop for a choice, put it with `AskUserQuestion`: the options you can see, and what each one costs. Never widen
scope to make an increment work.

## 5. Verify technically

Write tests **inside the increment that needs them**. Cover what the plan's proof names and every acceptance criterion of
the Agreement. Then select the checks from the diff, not from memory:

```bash
# The files the change touches, committed or not
{ git diff --name-only "$(git merge-base origin/master HEAD)"; git ls-files --others --exclude-standard; } | sort -u
```

| The diff touches | Run |
|---|---|
| Any `.cs`, `.csproj`, the `.sln` or `.editorconfig` | [The code style](../../.sdd/rules/dotnet.md#code-style), then [the coverage gate](../../.sdd/rules/dotnet.md#the-coverage-gate), whose first step is the whole suite |
| `release.yml`, `.gcloudignore`, or a new file or folder at the root | [The zip's file list](../../.sdd/rules/project-structure.md#what-the-release-zip-holds), with `release.yml`'s own command, read against `master`'s |
| `.github/` | ruff, actionlint and `check_tests.py`, as [the code style](../../.sdd/rules/dotnet.md#code-style) gives them, `python -m unittest discover -s .github/scripts`, and the workflow seen running on the pull request |
| Markdown | Every relative link and anchor in the changed files resolves |
| A test | It is read against [the test conventions](../../.sdd/rules/dotnet.md#tests): what its name says, and that it fails when that is wrong |
| Anything | The public-text check below |

**Before every push**, read the commit messages against [the commit
convention](../../.sdd/rules/commit-convention.md), since nothing else checks their footer and
wording, read the diff and the messages against [public text](../../.sdd/rules/public-text.md), and run:

```bash
# What a push would publish, against the shapes that are never published
python .github/scripts/check_private_text.py --range HEAD --not --remotes
```

```bash
# Each commit's subject, against the same grammar as the title
git log --no-merges --format=%s origin/master..HEAD | while read -r subject; do
  python .github/scripts/check_pr_title.py "$subject" || echo "refused: $subject"
done
```

A finding in an unpushed commit is fixed by rewriting that commit, since a later one would still publish it.

> [!IMPORTANT]
> **Never report success over a failing gate**
>
> Fix it, or stop and report it as a failure with its output. Name what ran, and what each run reported.

## 6. Update the documentation

Derive the stale set **from the diff**, using [the
checklist](../../.sdd/rules/documentation.md#finding-what-a-change-made-stale). The plan's **Documentation impact** is
the minimum. A choice the change makes is explained where [its
reach](../../.sdd/decisions/README.md#where-the-reasoning-goes-instead) says.

Do not defer this. A released plan carries no authority, so anything learned here and not written down is lost.

**Commit what the build changed in the plan**, which `/plan` committed in `.sdd/plans/`. Step 9 moves it.

## 7. Open the pull request

**For [a security fix](../../.sdd/rules/public-text.md#a-security-fix)**, first ask the person, with `AskUserQuestion`, whether
the deploying repository's change is prepared. Until it is, push nothing: a draft is public too.

Push once the checks of step 5 have passed, then open it as a draft. The title follows
[the commit convention](../../.sdd/rules/commit-convention.md): it becomes the commit on `master`. The description is the
implementation report, and it is public:

```markdown
## Ticket
<TICKET>. One line on what should become true.

## Plan
<link to the plan on the branch>

## What changed
<the delivered behaviour, in the ticket's vocabulary>

## Verification
<checks run and where, tests added, what they demonstrate>

## Changes to a gate
<each one, and what it allows that was refused before, or "none">

## Deviations
<each one, or "none">

## Release and deployment
<merged with Squash and merge, whether a tag has to follow, which version it moves, what the deploying repository has to change, or "none">

Refs: <TICKET>
```

```bash
# The title and the description, before they are published
python .github/scripts/check_pr_title.py "<title>" && python .github/scripts/check_private_text.py < <description file>
```

```bash
# Push the ticket's branch, by name
git push -u origin <TICKET>
```

```bash
# Open the draft
gh pr create --draft --base master --title "<title>" --body-file <description file>
```

CI runs on every push. Wait for it with `gh pr checks <number> --watch`, in the background, and fix a failure before
asking for a review.

## 8. Have it reviewed independently

A second agent that did not write the change reviews the draft. You do not review your own diff.

**For the first round**, and whenever a round below calls for a new one, launch a new
[`reviewer-agent`](../agents/reviewer-agent.md) with the Agent tool, never a fork, so it carries none of your context.
Pass neither a model nor an effort: its definition sets both. Give it only the pull request number, the round number,
the ticket's key and the plan's path, and tell it to:

- Read `gh pr view <number>`, `gh pr diff <number>`, each changed file in full, the plan's Agreement, `.sdd/rules/`,
  `.sdd/glossary.md`, `.sdd/decisions/README.md` and `README.md`.
- Review the change against them for defects, missing verification, security and reliability risks, private text, live
  runs the plan did not name, scope nobody asked for, and deviations or gate changes the description does not list.
- Check each of [the five conventions](../../.sdd/rules/gates.md#the-conventions): the commit messages, the title, the merge
  method the description names, the code style and the tests.
- Raise everything in one pass, and check each finding against the rest of the change before posting it.
- Read the earlier rounds' threads. Resolve each one whose fix it accepts, and reply on any whose fix it does not. A
  thread whose `Developer:` reply records the developer's decision is settled.

  ```bash
  # Resolve one thread, by the ID reviewThreads gives in GraphQL
  gh api graphql -f query='mutation { resolveReviewThread(input: {threadId: "<id>"}) { thread { isResolved } } }'
  ```

- Post nothing about a defect with a security consequence, not even that there is one. It goes in what you return.
- Post the other new findings in one review, from a JSON payload written outside the repository:
  `{"event": "COMMENT", "body": "<summary>", "comments": [{"path", "line", "side": "RIGHT", "body"}]}`. GitHub rejects the
  whole review over one comment that is not on a line of the diff, so check every anchor first. The summary opens
  `Reviewer #<round>`, counts the findings by grade, says how each of [the five
  conventions](../../.sdd/rules/gates.md#the-conventions) stands, and lists the changes to a gate.

  ```bash
  # The payload is public once posted, so check it first
  python .github/scripts/check_private_text.py < <payload> && \
    gh api repos/{owner}/{repo}/pulls/<number>/reviews --input <payload> --jq .html_url
  ```

- Start every comment with `Reviewer:` and its grade, and give it a suggestion that can be applied as is.
  **Request changes**: a defect, private text, a reliability risk, or something of the ticket missing.
  **Should fix**: a gap that will cost a later reader, but is not wrong yet. **Nit**: wording or formatting only.
- Edit no file of the repository, change no branch, and leave the pull request's state alone.
- Return only the review's URL, the comments it posted, the threads it resolved and any defect with a security
  consequence, or `nothing to add`, which it also says on the pull request in its first round.

**A defect with a security consequence that it returns** goes to the developer, who takes it to Jira. In code this
change wrote, fix it before going on, as [a security fix](../../.sdd/rules/public-text.md#a-security-fix) words it. Otherwise
write nothing about it here, in a test, a commit or a comment.

Then take each open comment in turn:

- **You agree.** Fix it, rerun step 5's checks for what the fix touches, commit, push, and reply with what changed and the
  commit, starting with `Developer:`.
- **You disagree, or you are unsure.** Do not reply. Finish the others, then bring it to the developer with your
  reasoning. They decide.

**Is another round worth it?** Say in two lines what this one raised and what a further reader could still find.

| After this round | Do this |
|---|---|
| Nothing to add from a `reviewer-agent` in its first round | Wrap up |
| Every fix applied its suggestion as is, or the same reviewer has nothing to add | A new `reviewer-agent`, or wrap up when it is not worth it |
| A fix departs from its suggestion | The same `reviewer-agent`, sent the new round number with `SendMessage` |
| A comment is disputed | Leave it a draft and ask the developer |
| The fifth round ends and another still looks worth it | Ask the developer whether to go on |

## 9. File the plan and offer it for the approving review

1. Resolve every `Reviewer:` thread that has been answered.
2. Bring the branch up to date with `master` when it is behind: `git fetch origin && git merge origin/master`, never a
   rebase of what is pushed. Rerun step 5's checks when the merge touched the code.
3. Move the plan in the last commit: `git mv .sdd/plans/<file> .sdd/released-plans/`, correct the links in it and to
   it, and push. The `docs(sdd)` commit goes in now, because a push after the approval dismisses it.
4. Bring the description up to date, checked as in step 7: `gh pr edit <number> --body-file <file>`. Its link to the plan
   names the filed plan by commit, `blob/<sha>/.sdd/released-plans/<file>`, because the branch is deleted at the merge.
5. Wait for `tests` and `text` to be green on the head.
6. Ask with `AskUserQuestion` whether to mark it ready. On a yes, `gh pr ready <number>`, and move the ticket to To
   review.

The approving review comes from an automated reviewer or a person, whichever the developer asks. When it requests changes,
take each point as in step 8, then ask again. **Never approve it, and never merge it.**

## 10. Report

```
Ticket:      <TICKET>   Path: <path>   Increments: <done>/<total>
Checks:      <each check run, with its result> · CI <run URL and result>
Coverage:    <the total, and the changed lines>
Live runs:   <none, or each one with the person's yes>
Gates:       <each change to a gate, or "none changed">
Review:      <rounds> rounds · <n> fixed · <n> disputed · <ready, or draft>
Next:        <who approves and merges, and whether a tag and a deployment follow>
```

Then the deviations, the documentation updated, and what is **not done** and why. On the small path, only the lines that
say something. Show the evidence rather than asserting it.

When a person's review comes in later, handle its comments as in step 8, leave the threads for the reviewer to
resolve, and reply in plain statements.
