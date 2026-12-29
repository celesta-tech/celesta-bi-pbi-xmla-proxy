# Commit convention

How a commit message and a pull request title are written, how each points back to its ticket, and where a ticket's
branch and its worktree are.

---

## The grammar

```text
type(scope)!: description (TICKET)

<optional body>

Refs: <TICKET>
```

- **type** classifies the change.
- **`!`**, optional, marks a breaking change.
- **scope** names the part of the repository that changed.
- **description** says what the change delivers, in the imperative, lower case, with no closing period.
- **TICKET** is the key of the ticket it delivers, in parentheses at the end, so the line on `master` says which
  ticket it belongs to.
- **footer** names the ticket again, where a tool can read it.

```text
feat(proxy): name the failed query in the error response (BI-123)
fix(xmla): close the reader before the connection (BI-124)
docs(sdd): adopt a spec-driven delivery process (BI-813)
```

> [!IMPORTANT]
> **It is the pull request title that must follow this**
>
> Pull requests are squash-merged with the pull request title as the commit's title, so the title becomes the single
> commit on `master`. Commits on a working branch matter far less: keep them useful for review, and get the title right.
>
> The `text` check runs on every edit of the title, drafts included, so a title that breaks the grammar or names no
> ticket is a red check. `python .github/scripts/check_pr_title.py "<title>"` runs the same check before the pull request
> exists.

---

## The merge method

**Squash and merge**, never a merge commit or a rebase, with the pull request title as the commit's subject and the branch's
messages as its body. A repository administrator sets GitHub to allow nothing else. The person who merges looks at
the button all the same.

---

## Types

| Type | For |
|---|---|
| `feat` | New or extended behaviour a caller or an operator can observe: a header, a field, a log field, a setting |
| `fix` | Corrected behaviour |
| `perf` | Same answers, measurably faster |
| `refactor` | Restructured code, behaviour unchanged, however large |
| `docs` | Documentation only: the process, rules, comments, `README.md` |
| `test` | Tests only |
| `build` | Dependencies and packaging |
| `ci` | Workflows and the checks they run |
| `chore` | Housekeeping that fits nothing above |
| `revert` | Undoing a previous change |

Choose the type by **what the change does for a caller or an operator**, not by how much code moved.

**`!` marks a change a caller or the deployer has to act on**: a header, a body field, a status code, a log field, an
environment variable, the entry point or the runtime, removed or changed in meaning.

### What the type does to the version

The person who tags chooses the version, from the titles merged since the last tag. While the version is below 1.0:

| Merged since the last tag | Version |
|---|---|
| A `feat` or a `!` | The minor moves: `v0.1.0` to `v0.2.0` |
| Anything else that changes what [the zip](project-structure.md#what-the-release-zip-holds) holds | The patch moves: `v0.1.0` to `v0.1.1` |
| Nothing that changes the zip | No tag |

---

## Scope

The scope is the part of the repository the change belongs to, as [project structure](project-structure.md) lays
it out.

| Scope | Covers |
|---|---|
| `proxy` | `Function.cs`: the HTTP contract, the retries, the logs |
| `xmla` | `Xmla/`: the seam around the ADOMD client |
| `release` | `release.yml`, `.gcloudignore` and what the zip holds |
| `ci` | The rest of `.github/` |
| `sdd` | `.sdd/`, `.claude/` and `CLAUDE.md`: the development process |

- Lower case.
- Omit the scope when a change spans several of them. A change to the tests takes the scope of what they test.

> [!WARNING]
> **The ticket key goes at the end, never in the scope**
>
> A key in the scope, as in `feat(BI-123): ...`, replaces the part of the repository the history groups by. The key
> ends the subject, in parentheses, and there is one, as there is one ticket per commit. Dependabot's titles, such as
> `chore(deps): bump <package> from <a> to <b>`, go without a key, because automation opens them and none delivers a
> ticket.

---

## Description

- Imperative mood: `add`, `fix`, `remove`, not `added` or `adds`.
- Say what the change does, not what the ticket asked for. Those diverge, and the commit records the former.
- No closing period. Keep the subject under about 72 characters, the key aside.
- Name the observable effect where you can. `fix(proxy): retry a query the server throttled` is useful.
  `fix(proxy): fix bug` is not.
- Never a subject that is meaningless out of context, such as `fix: address review comments`.
- Nothing [private](public-text.md): a commit message cannot be taken back once pushed.

## Body

Optional, and worth writing when any of these apply:

- The reason is not evident from the diff. Say why, not what.
- A deviation from the plan is being recorded.
- Something a future reader would otherwise have to reconstruct.

Do not restate the diff, and do not paste the plan. If the explanation is long enough to need sections, it belongs
where [its reach](../decisions/README.md#where-the-reasoning-goes-instead) says, with the commit linking to it.

---

## Footer

**Every commit ends with a reference to its ticket**, so a squashed commit's body names it even when a tool shows no
subject.

```text
Refs: BI-813
```

- **`Refs:` carries the key alone.** The ticket's address is a private hostname.
- **One line, at the end**, after the body and separated from it by a blank line. It is a
  [git trailer](https://git-scm.com/docs/git-interpret-trailers), so it parses as one.
- **One ticket per commit.** A commit that serves two is a commit that should have been two.
- **A title without a key carries no `Refs:`** either: Dependabot's.

Other trailers sit in the same block, one per line, with `Refs:` first.

> [!NOTE]
> **The pull request needs it too**
>
> The squashed commit on `master` takes the pull request title, and its body from the branch's commits. Every
> commit carries the trailer, so the body does, and `/implement` puts it on the pull request description as well.

---

## The ticket branch and its worktree

A ticket's work happens in its own worktree, on a branch named for the ticket.

- **The branch is the ticket's key**, `BI-123`, cut from `origin/master`. It is the pull request's head, so it never
  needs renaming. A ticket delivered in more than one pull request cuts it again from `origin/master`, in the same
  worktree, once the one before has merged.
- **The worktree is `.claude/worktrees/<KEY>`**, created with `git worktree add`, never with Claude Code's worktree tool
  by name, which names the branch `worktree-<name>`. One ticket has one worktree.
- **No session edits a file in the main folder**, the checkout every session opens first. Nothing enforces it here: it
  is a convention every session follows.
- **A link to a file, in a session's message to the person in the editor, starts at the main folder**, the folder
  the editor has open: `.claude/worktrees/<KEY>/Function.cs`, never `Function.cs`, which opens the main folder's copy
  instead of the ticket's. A link inside a file in the repository stays relative to that file, and a
  pull request's description, comments and replies name a file by its path from the repository's root.

```bash
# BI-123's worktree, on its branch, from master, run in the main folder: run in another worktree, it nests inside it
git fetch origin master && git worktree add -b BI-123 .claude/worktrees/BI-123 origin/master
```

A worktree under `.claude/` does not disturb the main folder's build: .NET skips folders that start with a dot. The push
hook is switched on once per clone and serves every worktree ([the gates](gates.md#switching-the-push-hook-on)).

---

## Relationship to the ticket

A pull request title is not the ticket, and copying one into the other damages both.

| | Says | Written |
|---|---|---|
| **The ticket** | What should become true, or what is broken, and why it matters | Before investigation, with the solution left open |
| **Commit subject** | What the change actually does | After the work, describing what was built |

**Keep them consistent without making them identical.** Someone who has read the ticket should recognise the
title as part of it:

- Start from the ticket's intent, or its summary when it has none, and say in Product language what this pull
  request delivers of it.
- Use the vocabulary the ticket and [the glossary](../glossary.md) already use.
- End it with the ticket's key.
- Do not contradict the ticket's scope. If the title cannot be written without stepping outside it, the scope has
  changed, and that is a conversation before it is a wording problem.

> [!TIP]
> **Set the title deliberately**
>
> GitHub prefills a pull request title from the branch name or the first commit, and neither follows this
> convention. Since that title becomes the commit on `master`, correct it when the pull request is opened rather
> than at merge time.

---

## What the engineer verifies

A message drafted from the diff is a draft. Before accepting it, confirm:

- The **description matches the change that was actually made**, not the intention it started from.
- The **type is right**, especially `feat` against `fix`.
- The **scope names the part** that actually changed.
- The **subject ends with the right ticket's key**, and the **footer names it**.
- The commit is **coherent and reviewable**: one logical change, not several unrelated ones.
- **Nothing private** has been introduced, in the message or in the change ([the rule](public-text.md)).

---

## Existing history

The history before this convention uses free-form subjects and merge commits. That history is not rewritten and is
not a defect. The convention applies from adoption onward.

---

## See Also

- [Project structure](project-structure.md) for where a scope name comes from
- [Documentation rules](documentation.md) for the prose conventions a body follows
- [The handbook](../handbook.md#the-pull-request-is-the-implementation-report) for what the pull request description
  carries
