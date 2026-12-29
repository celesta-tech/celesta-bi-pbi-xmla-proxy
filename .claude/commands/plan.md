---
description: "Agree one plan for a Story, a Bug or a Task: behaviour, approach, risks and proof. Ends with the confirmations that authorise implementation."
argument-hint: "[TICKET-KEY]"
allowed-tools: Bash, Read, Write, Edit, Glob, Grep, Agent, AskUserQuestion, EnterWorktree, Jira MCP
---

Produce one plan for the ticket `$ARGUMENTS`. The plan is an Engineering document carrying a Product-facing
agreement, and it authorises implementation once the confirmations its path and issue type require are recorded.

Write no definition in this command. Record no confirmation yourself.

## Preflight

### Jira

The ticket lives in Jira, so this command cannot plan without it. Before anything else, confirm the connection to the
site that holds the BI project. Make one cheap read-only call, such as the accessible-resources call, through whichever
Atlassian connector the session has granted for that site, and check that it returns.

If the Jira tools are absent from the session, or the call fails, **stop**:

```
✗ Jira is not connected.

The ticket cannot be read without it.
Authorise the Atlassian connector, then run /plan <TICKET-KEY> again.
```

Never ask for a token, an authorisation code or a callback URL. Connecting is done by the person in their own
connector settings.

Do not silently fall back to planning without the ticket. There is exactly one permitted exception: the person
deliberately pastes its content into the session. In that case, continue, and record in the plan that it was
supplied by hand rather than read from Jira.

## 1. Fetch the ticket

Fetch the Jira issue for the ticket key. If `$ARGUMENTS` carries no key, ask for one.

Display the result in this format and wait for confirmation before continuing:

```
✓ Jira ticket fetched: <KEY>
  Summary: <summary>
  Status: <status>
  Type: <type>
  Parent: <the epic, or none>
  Description: <description>

Does this match the ticket you want to plan for? (yes / provide a different ticket ID)
```

Read the parent epic and the linked issues too: a plan is judged against them, and a scope the epic gives the ticket
that the plan defers needs a follow-up ticket.

What the Description carries, and what makes it ready to plan, depends on the issue type.

| Type | The Description carries | Not ready when |
|---|---|---|
| **Story** (História) | A Product Intent: context, the intended change, expected outcomes, scope boundaries, guardrails and open evidence | It states no expected outcomes, or no scope boundaries |
| **Bug** (Problema) | A bug report: observed and expected behaviour, a reproduction, impact, regression window, scope and guardrails | It states no expected behaviour, or neither a reproduction nor a statement that it would not reproduce |
| **Task** (Tarefa) | Technical work, which has no `/spec` stage | Any of the three answers below is missing |

On any other type, **stop**: this flow has no readiness rule for it.

Once confirmed, check readiness against that row. If it is not ready, **stop**, name what is missing, and point at
`/spec`, except for a Task, whose answers are established here rather than sent back. Once it is ready, or is a
Task, move the ticket to Ready and assign it, as
[the handbook](../../.sdd/handbook.md#the-tickets-status-follows-the-stage) says.

A Bug with no reproduction plans the investigation first and the fix second. That is the honest shape of the work,
and it is not a reason to stop.

### A Task arrives without a Product Intent

A Task skips `/spec`, because Engineering owns both its cost and its benefit and there is no second party to agree
the value with. That saves a stage, and it removes the one thing `/spec` would have forced: someone asking whether
the change is worth its effort. So ask for all three of these here, before planning anything. Each needs an answer,
and "none" is one:

- **The value it brings, as evidence rather than an adjective.** What the current state costs without it, and what
  the change unblocks: failed requests per week, seconds per query, call sites touched by every change, versions
  behind, the size of the workaround. "It is messy" is not a value.
- **What must stay identical** to the callers and to whoever deploys the proxy, and how the change would be rolled back.
- **Whether an external clock applies**: an end of life, a deprecation, a dependency blocking other work. A deadline
  that exists outside our preferences is the strongest technical argument there is, and it is checkable.

Check the claim as well as recording it. Sometimes the code is fine and the pain came from one bad day. Say so if
that is what you find.

Once [step 4](#4-understand-the-codebase) has sized the effort, weigh it against that value before setting the
path. The engineer decides it, since a Task has nobody else to agree its value with. Record the weighing in
**Open questions** on the normal and high paths, and on the small path as a `Worth it:` line under **Agreement**,
which does not count as a question ledger. This is a judgement, not a threshold. Where the effort outweighs the
value, say so, and propose the smaller change that keeps most of it, or none.

## 2. Start the ticket's worktree

The ticket's work happens in its own worktree, `.claude/worktrees/<KEY>`, on a branch named `<KEY>`, and never in the
main folder other sessions share ([the rule](../../.sdd/rules/commit-convention.md#the-ticket-branch-and-its-worktree)).
Everything this command writes, the plan included, is written there.

From the main folder, in the first of these that applies:

| What exists | Do this |
|---|---|
| The session is already in `.claude/worktrees/<KEY>` | Nothing: carry on there |
| The folder `.claude/worktrees/<KEY>` | Enter it |
| The branch `<KEY>` checked out somewhere else, in the main folder or a worktree outside `.claude/worktrees/` (`git worktree list` shows where) | **Stop** and say where. The developer commits the work there and frees the branch, putting the main folder back on `master`, then runs `/plan <KEY>` again. Never switch the main folder's branch, nor move or force a worktree, yourself |
| The branch `<KEY>`, locally or on `origin` (`git ls-remote --heads origin <KEY>` prints it), with no worktree | `git fetch origin <KEY>` when it is on `origin`, then `git worktree add .claude/worktrees/<KEY> <KEY>`, and enter it |
| Neither | Create it from `origin/master`, then enter it |

```bash
# The ticket's worktree, on a branch named for its key, from master
git fetch origin master && git worktree add -b <KEY> .claude/worktrees/<KEY> origin/master
```

Enter it with `EnterWorktree`, passing its `path`. Never create it with `EnterWorktree` by `name`: that names the
branch `worktree-<name>`, which breaks the convention. In a session rooted in another repository it does not work: put
`-C <main folder>` after both `git` in the command above, and work there by absolute path.

**Then, whichever row applied**, when the branch's pull request has merged and `.sdd/plans/` there holds no plan for the
ticket, cut the branch again as [`/implement`](implement.md#1-find-the-plan) says, before writing the plan. When it holds
one, the branch was already cut again: carry on there.

When the session is in another ticket's worktree, say so and ask before moving, and stop without a yes: this ticket's
plan is never written on another ticket's branch. Run the commands above against the main folder, the parent of
`git rev-parse --path-format=absolute --git-common-dir`, as `git -C <main folder> ...`: run in the other worktree,
the relative path would create this ticket's worktree inside it.

## 3. Read the structure

| Read | Why |
|---|---|
| `.sdd/rules/` in full | They constrain the approach. A plan must not propose anything that contradicts one. [Public text](../../.sdd/rules/public-text.md) binds the plan itself |
| `.sdd/glossary.md` | So the plan uses the vocabulary the codebase and the ticket already use |
| `.sdd/decisions/README.md` | So the route can be checked against what has already been decided |

## 4. Understand the codebase

Inspect the code that already does this work before proposing a route. Establish:

- what exists and can be reused as it is
- what the current behaviour actually is, read from the code and its tests
- which files the change touches, and whether it changes what [the release
  zip](../../.sdd/rules/project-structure.md#what-the-release-zip-holds) holds
- the comments of everything the change calls into, not only what it changes: a constraint there binds its callers too
- whether any solution named in the ticket survives contact with the codebase
- what can be taken out before anything is added: a method, a setting or a step the change makes unnecessary. Subtract
  before you add, and say in the Design what the change removes
- whether the route you are forming contradicts a recorded decision. If it does, that is not a detail to settle
  inside the plan: either the route changes, or the decision is superseded through `/improve`, and the plan says
  which

Delegate a read-only mapping to [`repo-explorer`](../agents/repo-explorer.md), and checking the ticket's or a
proposal's claims to [`claim-checker`](../agents/claim-checker.md), one question or folder per agent so they run in
parallel on a cheaper model. Weighing what they return stays yours.

### A change to what a caller sees or waits for

Establish what the caller gets today and what it will get: the status, the body, the headers, the log fields. Where the
change touches a retry, a delay or a timeout, work out how long the slowest request can take before and after, what the
caller and the deployment allow, and which statuses make the caller send the request again. A deployed value is not written
here ([public text](../../.sdd/rules/public-text.md)): use the platform's public default, or name the limit without its
value, and leave the value in Jira. Say whether the change needs a `!`
([the version impact](../../.sdd/rules/commit-convention.md#what-the-type-does-to-the-version)).

### A change to how a credential is handled

Follow the credential from the request to where it is used, and name every log line, error and response it could reach. A
defect with a security consequence goes to the person and to Jira, and stays out of the plan. When the ticket is to fix
one, the plan is public too: it follows [the security-fix rule](../../.sdd/rules/public-text.md#a-security-fix), and its
order of deployment has the deploying repository's change prepared before the first push, the
plan's own included.

### Beyond this repository

Behaviour that matters is often somewhere else: the repository that calls the proxy, and the one that deploys it and holds
its version, its timeout and its environment variables.

Sibling repositories are checked out outside this one, wherever the developer cloned them: a `../` path from the
ticket's worktree reaches `.claude/worktrees/`, not them. Look for one by name near the main folder, the parent of
`git rev-parse --path-format=absolute --git-common-dir`, and ask the developer for its path when it is not there,
before deciding it is not cloned. Read them directly when the plan depends on what they do.

What a private repository says is cited as "read in the calling repository" or "read in the deploying repository", without
its details. They go in Jira.

On the [high path](../../.sdd/handbook.md#proportion) this is not optional. Widened investigation is what that path
buys in place of an extra signature, so read the repositories the change reaches and record what each one
established.

If a repository you need is **not** cloned, ask before cloning it. Say which repository, why this plan needs it, and
where it would go.

> [!CAUTION]
> **Another repository is read-only here**
>
> Never modify one, never commit in one, and never leave a branch checked out in one. A change that another
> repository needs is [its own ticket](../../.sdd/handbook.md#a-change-across-repositories), in its own repository, with
> its own plan. Say so in the plan and let it be scheduled, rather than reaching across and fixing it.

Report anything that contradicts the ticket's stated problem. Evidence outranks the ticket, and a released plan is
never evidence.

Every claim the plan makes about current behaviour carries how it was established: read, run, measured, or taken
from a recorded decision. A claim you could not establish is written as an assumption and named as one. It is not a
weaker fact.

## 5. Ask clarifying questions

Ask only the questions that change behaviour, scope, implementation or verification. Batch them into one
message. Route each one:

| Question is about | Who decides |
|---|---|
| Product meaning, value, scope, guardrails | Product Owner, except a Task's value, which the engineer weighs |
| Approach, structure, sequencing, risk | Engineer |
| A trade-off between the two | Shared, engineer explains the consequence |

Explain every technical conflict in terms of its Product consequence. That translation is the engineer's
responsibility, and this command performs it in writing.

Use `AskUserQuestion` where you can offer two to four concrete answers and say what each one means. Use prose where
the question is open. Offering three options when the real answer is a fourth quietly leads the decision,
and the point of asking is to find out what they think.

## 6. Set the path, then capture the plan

Decide the path from the triggers in [the handbook](../../.sdd/handbook.md#proportion), and **record it with the
trigger that set it**. `/implement` reads it, so a wrong path here becomes a wrong gate later.

```
Path: small | normal | high
Because: <the trigger, or "none of the triggers apply">
```

Every path writes a plan file at `.sdd/plans/<TICKET>-<title>.md`. What differs is how much is in it.

On the **small** path, this is the whole plan:

```markdown
# <TICKET>: <title>

> [!NOTE]
> **Historical record once released**
>
> Not a source of truth for current behaviour.

Path: small
Because: none of the escalation triggers apply

## Agreement
<what will be observably true when this ships, in a sentence or two>
<how it will be proven>
Worth it: <on a Task, the value weighed against the effort, and the verdict>

## Approach
<the change, in a few lines>
Files touched: <the files, and whether the zip changes>
Documentation impact: <what goes stale, or "none">

## Confirmations
- Technical-readiness:
```

No question ledger unless a question actually arose, and no increment list for a single increment. If either of
those turns out to be needed, the change was not small: set the path to `normal` and write the full plan.

On the **normal** and **high** paths, write the full plan to `.sdd/plans/<TICKET>-<title>.md`:

```markdown
# <TICKET>: <title>

> [!NOTE]
> **Historical record once released**
>
> Not a source of truth for current behaviour.

Path: <normal|high>
Because: <the trigger>

## Agreement

### Behaviour
What will be observably true when this ships, in the language of the ticket.

### Scope
What this change covers, and what it deliberately leaves alone.

### Trade-offs and risks
Each one with its Product consequence stated plainly.

### Proof
How each expected outcome and guardrail will be demonstrated: the tests, any live run, and which inputs this repository
does not write each test covers.

## Approach

### Files touched
Each file or folder the change touches, and what it changes there. Any change to a gate.

### Design
The route chosen, and the routes rejected with the reason. What would have been built had the requirement been there
from the start, and where the route differs from it, why: redesign, don't bolt on. A redesign named here is in scope
for `/implement`; one named nowhere is an opportunistic refactor. What the change removes.

### Increments
Ordered, each independently committable, all in one pull request. Prefer an increment that delivers observable
behaviour or a piece of learning. Where an increment can deliver neither, say what it enables. New behaviour that
must stay off once merged says how it stays off.

### Release and deployment
Whether a tag has to follow, the version it moves, what the deploying repository has to change, and in which order.

### Documentation impact
Per audience: which documents and comments this change makes stale, so implementation has a target. A
choice this change makes gets a decision record only when it reaches across the repository; one that protects a
single place is a comment beside it ([where the reasoning goes](../../.sdd/decisions/README.md#where-the-reasoning-goes-instead)).

### Discovery
Only if a question is open: the question, the condition that closes it, what it runs, and who the answer
goes back to.

## Open questions

Every question raised while planning, each carrying its resolution and who decided it.
Add a question the moment it appears. Tick it only once it is settled.

- [x] Q1: <question> -> <resolution, and who decided>
- [ ] Q2: <question>

## Confirmations

- Product-alignment:
- Technical-readiness:
```

On a **Task**, omit the Product-alignment line entirely rather than leaving it blank. An empty line nobody is going
to sign reads as missing, when it is in fact not required.

The **Agreement** section is what Product reads and confirms. Everything below it is Engineering detail. Neither
section restates the other.

Before the plan is shown to anyone outside the session, or pushed, read it against
[public text](../../.sdd/rules/public-text.md) and pass it through the check:

```bash
# The plan, against the shapes that are never published
python .github/scripts/check_private_text.py < .sdd/plans/<TICKET>-<title>.md
```

**Then commit it** on the ticket's branch, open questions included, as `docs(sdd): add the <topic> plan (<TICKET>)`. Answers
and confirmations are later commits. A push publishes all of them, so on a security fix it waits as [the
rule](../../.sdd/rules/public-text.md#a-security-fix) says.

## 7. Resolve, never defer

Record every question in **Open questions** as it appears, and close each one there. A question is ticked only when
exactly one of these is true and written next to it:

- it is answered, and the answer is reflected in the plan
- it is named as explicit discovery work, with the condition that closes it, what it runs and who the answer goes
  back to. Naming it authorises the experiment and nothing beyond it: what the discovery finds returns for a
  decision before any increment depending on it is built

A throwaway experiment may settle a question now, before any confirmation: in a scratch copy, with no live run and no
production code kept. The plan records what it showed.

An unticked box blocks approval. If a question cannot be closed either way, the plan is not ready: say so, and say
what would make it ready.

Keep the ledger even after every box is ticked. It records what was asked and how it was settled, which is the part
that would otherwise be lost once the plan stops being a source of truth.

## 8. Ask for the confirmations the path and the issue type require

[The authorisation matrix](../../.sdd/handbook.md#authorisation) says which lines apply to this path and this issue
type. Ask for those, and not for the others.

While a question is open, leave the lines blank and put the open questions to the person instead. Once every box is
ticked, present the Agreement, then ask for the lines that apply, each with a name and a date:

```
Product-alignment: <name>, <date>
Technical-readiness: <name>, <date>
```

Do not write any of them yourself until the person gives them. `/implement` refuses while a required confirmation is
absent, or while any box in **Open questions** is still unticked.

## 9. Report

State the plan path, the increments with their sizes, the files touched, whether a release follows, the documentation
impact per audience, any discovery work, and anything the investigation contradicted in the ticket.
