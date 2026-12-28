---
description: Turn one sentence into the smallest change that makes an improvement last, applied to the current work and encoded where future work will meet it.
argument-hint: "<the improvement, in a sentence>"
allowed-tools: Bash, Read, Write, Edit, Glob, Grep, AskUserQuestion, EnterWorktree, Jira MCP
---

Take the improvement in `$ARGUMENTS` and make it stick.

This command runs at any point in the flow, with or without a ticket in progress. A single clear sentence is enough
to start, and the sentence does not have to be well formed.

## 1. Say it back

Restate the improvement in one sentence and confirm you have it right. If it could mean two different things, ask
which before touching anything.

Note which ticket surfaced it, if any. That context often explains the improvement better than the sentence does.

## 2. Land it somewhere

**Never write on `master`, nor in the main folder.** An improvement is a change like any other, so it needs a ticket
that records why it happened and a branch that carries it to review, in the ticket's own worktree
([the rule](../../.sdd/rules/commit-convention.md#the-ticket-branch-and-its-worktree)). Settle both before touching a
file.

Searching is read-only and can happen anywhere. Writing cannot.

```bash
# Where you are, and whether anything is already in flight
git branch --show-current
git status --short
```

| What you find | Do this |
|---|---|
| A ticket branch, and the improvement belongs to that ticket | **Use it.** The improvement is part of that change, and step 3 applies it there, in that ticket's worktree. No new ticket. |
| A ticket branch, and the improvement is unrelated to it | It needs its own ticket, branch and worktree. Landing it here buries an unrelated change inside someone else's review. |
| `master`, or a branch carrying no ticket key | It needs its own ticket, branch and worktree. |

When it needs its own, **offer to create both** with `AskUserQuestion` rather than announcing it:

| Option | What happens |
|---|---|
| Create the ticket and the branch | A Task (Tarefa) in the `BI` project, summarising the improvement in the person's own words, then its worktree on a branch cut **from `origin/master`**, never from wherever you happen to be standing, and its plan through `/plan` before step 7 writes |
| I already have a ticket | They give the key, and you create its worktree from `origin/master` with it, or enter it when it exists, and plan it through `/plan` before step 7 writes when it has no plan |
| Just tell me what you would change | You run read-only through to step 8 and write nothing, step 3 included. The report becomes the proposal. |

The worktree is made and entered as [`/plan` does it](plan.md#2-start-the-tickets-worktree), against the main folder,
the parent of `git rev-parse --path-format=absolute --git-common-dir`: `git -C <main folder> fetch origin master &&
git -C <main folder> worktree add -b <KEY> .claude/worktrees/<KEY> origin/master`, then `EnterWorktree` with its
absolute `path`. Run from another ticket's worktree, a relative path would create this one inside it, where removing
the other deletes it. When the session started in another ticket's worktree, enter that one again once step 8 has
reported, so its work carries on where it was.

The third option matters. An improvement that turns out to need no change at all, because the guidance already
exists, should not leave a ticket behind.

Draft the ticket summary and description from the sentence and from what step 1 established, and show them before
creating anything. The person is the reporter, and the words should be theirs.

If Jira is not reachable, say so and ask for the key rather than proceeding without one. Never invent a ticket key,
and never fall back to writing on `master` because the tooling was unavailable. This binds the paths that write;
report-only needs no ticket and can go ahead.

## 3. Apply it to the work in hand

If there is work in flight that this improvement affects, **apply it there first**, before deciding where it gets
encoded.

An improvement that only takes effect next time is an improvement nobody has felt yet, and the current change is
the cheapest place to find out whether it actually helps.

## 4. Find what it touches

Search before writing. An improvement almost never lands on empty ground.

- **Rules**, for an instruction that already covers this, or contradicts it.
- **Decisions**, for a choice this would reverse or reopen.
- **Commands**, and the subagents under `.claude/agents/` they delegate to, for a step that already does it, or
  that would now do the wrong thing.
- **Automation**, for a test, a check or a workflow step that enforces the old behaviour.
- **Documentation**, for a statement or a comment that this makes untrue.

Report what you found, **and what you searched**, before proposing anything. "Nothing covers this" is a claim about
absence, which is the hardest kind to establish and the easiest to get wrong. Say where you looked, so the person can
tell the difference between a gap and a search that missed.

> [!IMPORTANT]
> **"It is already written" is a valid outcome**
>
> If the guidance exists and is simply not being followed, say so and point at it. Writing it a second time creates
> two copies to maintain and does nothing about the reason it was missed. The real improvement may be to move it
> somewhere people actually meet it, or to automate it.

## 5. Check whose decision it is

Apply it yourself when it falls within the team's authority.

Bring in the accountable person first when the improvement touches **Product meaning**, **architecture**
or **safety**. Say who you think that is and why, rather than proceeding and mentioning it afterwards.

## 6. Choose the mechanism

Exactly one of these, and sometimes none.

| Mechanism | Use when | Lands in |
|---|---|---|
| **Automation** | The behaviour is objective and repeatable, so a check can enforce it without anyone remembering | A test, a script in `.github/scripts/`, or a workflow step |
| **Rule** | Future work needs a standing instruction, and there is no interesting alternative to it | `.sdd/rules/` |
| **Decision** | The choice carries real trade-offs worth recording with their context and consequences | `.sdd/decisions/`, or a comment beside the code when it [reaches no further](../../.sdd/decisions/README.md#where-the-reasoning-goes-instead) |
| **Command** | AI behaviour should change at a specific stage, or in the work a stage delegates | `.claude/commands/`, or the subagent's definition under `.claude/agents/` |
| **None** | It was a one-off. The work is done and nothing needs to outlive it | Nowhere |

Where more than one fits, put it to the person with `AskUserQuestion`, describing what each choice would mean in
practice rather than only naming it. Automation and a rule are not equivalent: one enforces, the other reminds.

### Before choosing Rule, name the carrier

A rule takes effect through one of exactly two things.

| Carrier | How it takes effect |
|---|---|
| **An agent applies it** | The behaviour happens in this repository, and `.sdd/rules/` is read before every plan and every implementation. A subagent under `.claude/agents/` reads only what its definition names, so a rule for work a stage delegates is also linked from that definition |
| **A check enforces it** | A test or a CI step. Stronger, because it does not depend on anyone reading anything |

Where both are possible, take the check and ask whether the rule is still needed at all. A rule relies on being read
at the right moment; a check does not.

> [!WARNING]
> **Decline a rule that nothing can carry**
>
> Guidance aimed at behaviour outside this repository has nothing here that reads it or enforces it. A rule about
> how another repository's people work, or about a step in a cloud console, will not be read at the moment it
> applies and will change nothing on the next ticket. It looks like progress and produces none.
>
> Decline it, say why, and say where it belongs instead: the other repository's own process, or the system that
> performs the behaviour.

## 7. Make the smallest change that lasts

**A change to a [gate](../../.sdd/rules/gates.md) is never yours to decide.** Ask the person first, and list it in the
pull request's description. An improvement that makes a gate easier to pass is a weaker gate.

**Plan it first when the ticket has no plan.** Before this step writes on the ticket step 2 created, or on the one
whose key the person gave, run [`/plan`](plan.md) with its key and what steps 4 to 6 settled when `.sdd/plans/`
holds no plan for it. Write nothing until the plan carries the confirmations its path and issue type require and
no open question, as [the handbook](../../.sdd/handbook.md#what-authorises-each-transition) says.

- **Edit before creating.** A sentence in an existing document beats a new document. A new file is justified when
  the subject has no home, not when it is easier to start fresh.
- **Reconcile, do not stack.** If this contradicts existing guidance, amend that guidance or supersede it
  explicitly. Two documents disagreeing is worse than the original problem.
- **Delete what it supersedes, in this change.** Obsolete guidance left behind is the next contradiction.
- **Keep the wording short.** Rules are read before every task, so every added line is paid for repeatedly.
- **Follow the documentation rules** for whatever you write, including linking rather than repeating.

A decision record is never edited to change its meaning. If a decision is reversed, mark the old one
`Superseded by <slug>` and write a new one. If it reaches no further than one place in the code, mark it `Obsolete`
with a link to that place, and move its rationale into a comment there. Either way, mark its line in
[the decisions index](../../.sdd/decisions/README.md) the same way.

## 8. Report

```
Improvement:  <the sentence, as understood>
Landed on:    <TICKET> on <branch>, with its plan's path, or "nothing written"
Applied now:  <what changed in the work in hand, or "nothing in flight">
Encoded as:   <mechanism> in <path>, or "nothing, one-off">
```

Then:

- **Removed**, what obsolete guidance went with it.
- **Reconciled**, what existing guidance was amended and why.
- **Needs a decision**, if anything is waiting on an accountable person.
- **Not done**, if you stopped short of something and why.
