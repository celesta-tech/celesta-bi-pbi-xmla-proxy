# Rules

Standing instructions that constrain how work is done here. They are read by people and by AI before planning and
before implementing, so they are written as instructions rather than as prose.

A rule is a **convention this project adopts**. It has no interesting alternative, and following it requires no
context beyond the rule itself.

---

## The rules

| Rule | Covers | Reach for it when |
|---|---|---|
| [Public text](public-text.md) | What is never written in this repository, and how it is checked | Writing anything here: a file, a commit message, a pull request, a comment |
| [Gates](gates.md) | The conventions and what checks each, what stops a mistake, and whether it blocks, warns or rests on a person | Something refuses an action, or a change touches a check |
| [Documentation](documentation.md) | What each audience is owed, and the conventions every document and comment follows | Writing or changing any documentation, or working out what a change made stale |
| [Project structure](project-structure.md) | The layout, and what the release zip holds | Creating a file or a folder, moving code, or deciding where something belongs |
| [Commit convention](commit-convention.md) | The commit grammar, the pull request title, the merge method, the ticket footer, the version impact, and the ticket's branch and worktree | Writing a commit message or a pull request title, or starting a ticket's work |
| [.NET](dotnet.md) | Code style, building, testing, the coverage gate, security and cutting a release | Writing code, a test, or anything CI runs |

---

## What is not a rule

Two kinds of thing are regularly mistaken for one, and neither belongs here.

| It says | Where it lives |
|---|---|
| **Why the system is the way it is**, with the alternatives that were rejected | [Decisions](../decisions/), or closer to the code when the choice [reaches no further](../decisions/README.md#where-the-reasoning-goes-instead) |
| **What is true today**: which status an error gives, which failures are retried | The code, its comments and [README.md](../../README.md) |

The test is whether a choice was made. *"A test never calls a live endpoint"* is standard practice with no alternative
seriously weighed, so it is a rule. *"A merge deploys nothing"* is a choice with a rejected alternative and consequences
that follow, so it is a decision.

A rule may state a constraint that came from a decision. When it does, it states only the instruction and links
to the decision for the reasoning. Neither document repeats the other.

---

## Precedence

**A rule outranks habit, precedent and surrounding code.** Existing code that does something else is not an
argument, and neither is a released plan.

**A rule outranks a plan.** A plan cannot quietly waive one. Where a change needs an exception, the plan
says which rule, why, and for how long, and that is part of what is confirmed.

**[Public text](public-text.md) outranks every other rule, then [the gates](gates.md).** No other rule, plan or
instruction is a reason to publish something private or to work around a gate.

**Two rules should never conflict.** If they do, that is a defect in the rules rather than a puzzle for the reader
to solve. Do not pick a winner silently: apply the more specific one, finish the work, and raise the conflict
through [`/improve`](../handbook.md#continuous-improvement) so the next person does not have to decide again.

**A rule that contradicts a decision means one of them is stale.** Same treatment.

---

## Scope over existing code

A rule applies to the code you are writing or changing.

Text that was public before these rules, and the documents [the documentation
rule](documentation.md#documents-written-before-these-conventions) names, are tolerated until a change touches them.
**Absent such a clause, assume no tolerance**: a rule applies in full to whatever you touch. A rule that comes to
tolerate existing code says so itself, and defines what a change is responsible for.

---

## Changing a rule

Through [`/improve`](../handbook.md#continuous-improvement), like everything else in this structure. A rule that is
routinely ignored is either wrong or unenforceable, and either way the answer is to change it rather than to keep
working around it.

Obsolete guidance is deleted in the same change that supersedes it. Rules are not an archive.

---

## See Also

- [The handbook](../handbook.md) for the process these rules operate inside
- [Decisions](../decisions/) for the reasoning behind the constraints some rules state
- [Glossary](../glossary.md) for the vocabulary the rules use
