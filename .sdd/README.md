# SDD

How change is delivered in this repository: the working agreement, the rules that constrain the work, the
decisions that explain the system, and the artifacts each delivery produces.

Everything here is plain Markdown in the repository, so a person reading a checkout and an agent working in one
have exactly the same information.

---

## Start here

| You want to | Go to |
|---|---|
| Set up and make your first change | [CLAUDE.md](../CLAUDE.md), then [the .NET rule](rules/dotnet.md) for running the tests |
| Know what may be published, and what stops a mistake | [Public text](rules/public-text.md) and [the gates](rules/gates.md) |
| Understand how work flows and who decides what | [Handbook](handbook.md) |
| Know a convention before writing something | [Rules](rules/) |
| Understand why the system is the way it is | [Decisions](decisions/) |
| Look up what a term means | [Glossary](glossary.md) |
| See what a past delivery intended | [Released plans](released-plans/), bearing in mind they are historical |

---

## The flow

Four stages, `/spec`, `/plan`, `/implement`, then merged, released and deployed. Who is accountable at each, what
authorises moving between them, and what "done" means are in [the handbook](handbook.md#the-flow).

## Commands

| Command | Starts | Definition |
|---|---|---|
| `/spec` | A need or a defect becomes a plannable ticket in Jira | [The `/spec` definition](../.claude/commands/spec.md) |
| `/plan` | One plan, agreed and authorised | [The `/plan` definition](../.claude/commands/plan.md) |
| `/implement` | The change, verified, documented and offered for review | [The `/implement` definition](../.claude/commands/implement.md) |
| `/improve` | Any improvement to this structure | [The `/improve` definition](../.claude/commands/improve.md) |

What follows the merge has no command. A person tags the release and another repository deploys it, and closure is a
Product decision.

> [!NOTE]
> **Why the commands are not in this directory**
>
> Their location is fixed by the tooling, so they live under `.claude/commands/` and are indexed here instead.
> `CLAUDE.md` stays at the repository root for the same reason, which is why it delegates to [the rules](rules/)
> rather than restating them. The subagents the commands delegate to live under
> [the agents directory](../.claude/agents/) for the same reason, each definition naming its task, model and effort.

---

## What lives here

| Path | What it is |
|---|---|
| [The handbook](handbook.md) | The working agreement: stages, accountability, gates, Definition of Done |
| [The glossary](glossary.md) | Domain and codebase vocabulary, one definition per term |
| [Rules](rules/) | Standing instructions, with an index and precedence in its own README |
| [Decisions](decisions/) | Why the system is the way it is, never deleted |
| [Plans](plans/) | One plan per delivery item not yet merged |
| [Released plans](released-plans/) | Plans whose delivery has merged, moved there by the pull request that shipped them |
| [Reference](reference/) | Reasoning a rule links to and nobody needs before every task, such as [testing at the boundaries](reference/testing-at-the-boundaries.md). Read when a rule is questioned, never as an instruction |

---

## What lives elsewhere

Documentation belongs to its audience, not to this directory. What each audience is owed is defined in
[documentation rules](rules/documentation.md).

| Audience | Where |
|---|---|
| Developer | [CLAUDE.md](../CLAUDE.md), [the rules](rules/), the XML comments in the code |
| Caller or operator | [README.md](../README.md): the HTTP contract, the status codes, the log fields, the retry variables, the release |

---

## Changing any of this

Through [`/improve`](../.claude/commands/improve.md). One sentence from anyone, at any point in the flow, is
enough to start. The improvement is applied to the current work immediately, then encoded in exactly one place:
an automation, a rule, a decision, or a command.

Obsolete guidance is deleted in the same change that supersedes it.
