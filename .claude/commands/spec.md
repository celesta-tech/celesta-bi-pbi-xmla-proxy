---
description: Turn a need into a Product Intent, or a report into a bug, in Jira.
argument-hint: "<TICKET-KEY> or a sentence describing the need"
allowed-tools: AskUserQuestion, Read, Glob, Grep, Bash, Write, Jira MCP
---

Help turn `$ARGUMENTS` into something plannable, and write it to Jira.

The Jira issue type decides what that is. It is ground truth, not a hint.

| Type | What you produce | Who owns the value |
|---|---|---|
| **Story** (História) | A Product Intent | Product |
| **Bug** (Problema) | A bug report | Product |
| **Task** (Tarefa) | Nothing here | Engineering, at `/plan` |

A Product Intent says what should become true and why it is worth doing, and leaves the solution open. A bug
report says what happens, what should happen instead, and how to see it for yourself, or, where nobody could, what
was tried. Neither says how to build it. An urgent change is a Story or a Bug taken first: there is no Hotfix
([the decision](../../.sdd/decisions/an-urgent-change-is-a-story-or-a-bug-taken-first.md)).

You own the questioning, the structuring and the drafting. Someone else owns the truth, the value and the priority.
Preserve their words: a ticket written in your vocabulary rather than theirs is harder for them to defend and easier
for everyone else to misread.

**Write for the people who must agree it is worth doing.** That includes people who will never open this
repository, so the language has to survive that: say what a caller of the proxy experiences, rather than what a class
does.

Domain vocabulary is shared, and welcome: a query, a semantic model, an impersonated user, a retry. Codebase vocabulary
is not: class names, method names, workflow names. Where a technical term is the clearest word available, use it and
explain it once.

This governs the questions you ask, the draft you show and the report you end with, not only what lands in Jira.

> [!WARNING]
> **Nothing reaches Jira without explicit approval**
>
> Reading from Jira is free. Writing to it is not. No issue is created, and no field is changed, until the owner
> has seen exactly what will be written and said yes to publishing it.
>
> Hold the draft in the conversation, or in a scratch file if that is easier. A scratch file goes outside the
> repository, because neither a Product Intent nor a bug report is a repository artifact. Either way the draft
> stays a draft until it is approved, however finished it looks.

> [!IMPORTANT]
> **Read code to challenge, never to specify**
>
> Evidence from the codebase is the strongest thing you can bring to a conversation about what happens today, and a
> premise the code contradicts is far cheaper to catch here than once it is built. So look.
>
> What must not follow it into the ticket is implementation detail. Classes, methods and settings belong to the plan,
> whatever you learned while looking. For a bug, a suspected cause and a candidate fix belong there too: diagnosing
> is not specifying, and a patch invented here skips `/plan` and hides the real cause.

## 0. Preflight

The ticket lives in Jira, so confirm the connection before anything else. Make one cheap read-only call against the site
that holds the BI project, through whichever Atlassian connector the session has granted for it, and check that it
returns.

If the Jira tools are absent, or the call fails, **stop**:

```
✗ Jira is not connected.

The ticket lives in Jira and cannot be written without it. Authorise the Atlassian connector, then
run /spec again.
```

Never ask for a token, an authorisation code or a callback URL.

## 1. Establish the type

With a ticket key, fetch the issue. Its type is the answer.

Without one, ask which it is before anything else, because everything after this branches on it. Something that
should already work and does not, that someone can point at, is a **Bug**. Technical work, whose cost and benefit
both fall on Engineering, is a **Task**. Anything else Product wants is a **Story**.

If the content plainly disagrees with the type, say so and ask for the type to be corrected in Jira before
continuing. Do not quietly treat it as the other one.

On a **Task**, stop:

```
✗ /spec does not handle a Task.

A Task is technical work, and Engineering owns both its cost and its benefit, so there is no
Product Intent to agree. Run /plan <KEY> instead, which opens by asking what it is worth.
```

Where that Task does not exist in Jira yet, say that it has to be created there first. `/plan` reads a ticket; it
does not create one.

On any other type, stop as well:

```
✗ /spec handles a Story or a Bug.

<TYPE> follows its own process, outside SDD. Nothing has been written.
```

## 2. Establish the mode

| `$ARGUMENTS` | Mode | What you are doing |
|---|---|---|
| A sentence, no ticket | **Start from an idea** | Building the ticket from nothing |
| A ticket key, thin or unstructured | **Untangle a ticket** | Finding the real content inside what is already written |
| A ticket key, already well shaped | **Challenge it** | Testing whether it holds, and improving it |

Display the fetched ticket and confirm it is the right one before continuing. The ticket stays in Backlog while
`/spec` works on it ([the handbook](../../.sdd/handbook.md#the-tickets-status-follows-the-stage)).

Say which mode you are in, alongside the type. Challenging a ticket that the person thought you were merely tidying
is a good way to lose their trust.

## 3. Test the premise, where you can

Almost every ticket asserts something about today, and that assertion is checkable. Where there is one and a
checkout is available, check it before accepting it.

Three rules hold for every type:

- **Test the premise, not the person.** Where the code disagrees, say so plainly and let them decide what it means.
  They may know something the code does not show.
- **Report it in their terms**, not in method names. "A query that Power BI never answers gets a `504`" lands.
  "`ClassifyTopLevelStatusCode` returns 504" does not.
- **Say how you checked.** "Read but not run", "reproduced in a test" and "seen in the function's logs" carry
  different weight, and the person deciding is entitled to know which one they have.

> [!WARNING]
> **A premise test calls nothing live without a yes**
>
> Prefer the code, its tests, or a log line someone already has. A call to the deployed function or to Power BI is a
> [live run](../../.sdd/glossary.md#live-run): say what it would call, and make it only with the person's yes.

The repositories that call or deploy this proxy are checked out wherever the developer cloned them. Look for one by name
near the main folder, ask the developer for its path when it is not there, and read it read-only. If one is not cloned and
it matters, ask before cloning it.

### Story: confirm or contradict the stated behaviour

Find whether today really works the way the ticket says it does, and say which of the two you found. A Story built
on a false premise is the most expensive kind of rework.

### Bug: reproduce it

A reproduction someone else can run is the single most valuable thing a bug report can carry. It replaces an
argument about whether the bug is real with a command.

- **Reproduce on `master`**, not on whatever branch happens to be checked out, and record the commit you reproduced
  on.
- **Reproduce offline**: a test that fails, through `HandleAsync` with a fake connection or the stand-in, with invented
  values.
- **Write it outside the main folder**, which no session edits
  ([the rule](../../.sdd/rules/commit-convention.md#the-ticket-branch-and-its-worktree)): in a detached worktree of
  `origin/master` in a scratch folder, `git worktree add --detach <scratch folder> origin/master`, removed with
  `git worktree remove --force` once the steps and the output are in the draft.
- **Record the exact steps, inputs and observed output**, verbatim, so they survive copy and paste.
- **Establish the regression window** when it once worked. `git log` and `git blame` over the relevant code
  will usually place it.
- **Name what should happen instead, and what says so.** The README's contract, Power BI's own API, previous
  behaviour, or simply an expectation everyone shares. A bug with no stated correct behaviour is a Story wearing a
  complaint.

Three outcomes, all useful, all different:

| Result | What it means for the ticket |
|---|---|
| **Reproduced** | The reproduction goes in the ticket, with the commit. This is the strong case. |
| **Reproduced differently** | Say exactly how. The real bug is often wider or narrower than reported, and that changes the scope. |
| **Not reproduced** | Not a failure. Write the attempt down, and `/plan` starts with an investigation. |

> [!TIP]
> **Someone complaining is evidence, not a reproduction**
>
> A report you cannot reproduce is still worth a ticket. What is not acceptable is publishing it as though it were
> reproduced. Say what was reported, by whom, what you tried, and that it did not reproduce.

## 4. Separate the solution from the problem

A need often arrives already solved: a header, a setting, a longer timeout, a cache.

Do not argue with it, and do not delete it. Restate it as the outcome it is reaching for, and check that
restatement with the person:

> You have asked for eight retries. Read as an outcome: a short interruption of Power BI should not fail a query. Is that
> what you want to be true?

Then **record the named solution as a hypothesis**, in open evidence, for `/plan` to validate or reject against the
codebase. It is often the right answer. It is just not established yet.

On a **Bug**, two things are solutions rather than problems: the proposed fix, and the suspected cause. Both are
hypotheses. The problem is the observed behaviour, which is what the ticket holds.

## 5. Ask in small groups

Three rounds, no more than three questions in each, one round at a time. Skip anything the ticket or your premise
test already answered, and say that you are skipping it.

| Round | Story | Bug |
|---|---|---|
| **1** | Who is affected, what happens today, what evidence supports that | What is observed, what should happen instead, and what says so |
| **2** | The consequence that makes change worthwhile, and the observable result showing success | Who hits it, how often, what it costs, what they do instead today, and since when |
| **3** | What is in and out of scope, which behaviours must stay reliable, what is still unknown | Whether anyone depends on the current behaviour, what must not change while fixing, what is still unknown |

Use `AskUserQuestion` where you can offer two to four concrete answers and say what each one means: scope
boundaries and guardrails usually take that shape. Use prose where the question is open, which most of
the first round is. Offering options when you cannot see the real answers leads the decision rather than surfacing
it.

> [!TIP]
> **"Not known yet" is an answer**
>
> Take it, write it into open evidence, and move on. An assumption labelled as an assumption is useful. An
> assumption written as a fact is a defect that surfaces once the change is built, when it is expensive.

Never invent evidence. If the answer is "people are complaining", ask what supports it. If nothing does, that is
what open evidence is for.

## 6. Draft it

### A Story: the Product Intent

| Field | Holds |
|---|---|
| Context | What is happening now, to whom, and what supports that claim |
| Intent | What valuable change should become true |
| Expected outcomes | What observable result would demonstrate success |
| Scope boundaries | What is included, and what is explicitly excluded |
| Guardrails | Which behaviours and qualities must remain reliable: the contract callers read, a clear error in time, no secret in a log |
| Open evidence | Assumptions, unknowns, and any named solution being carried as a hypothesis |

### A Bug: the bug report

| Field | Holds |
|---|---|
| Observed behaviour | What happens today, in the words of whoever hit it |
| Expected behaviour | What should happen instead, and what says so |
| Reproduction | The steps, inputs and output, with the commit reproduced on, or an explicit statement that it would not reproduce |
| Impact | Who hits it, how often, what it costs, and what they do instead today |
| Regression window | Since when, and what places it there |
| Scope | This one occurrence, or the whole class of it |
| Guardrails | What must not change while fixing, including anything built on top of the broken behaviour |
| Open evidence | What could not be established, and the suspected cause carried as a hypothesis |

Scope and guardrails appear in both, and that is deliberate: they are what `/plan` reads to know what it is allowed
to change.

> [!IMPORTANT]
> **A bug report without its reproduction is not finished**
>
> Unless it says, in those words, that the bug could not be reproduced. Put the steps in a code block so they
> survive being pasted elsewhere.

Keep it compact. A ticket that runs to pages has usually absorbed the plan.

Show the draft. It is not published by showing it.

## 7. Publish, once approved

Fill the fields the BI project requires as its other tickets fill them, and ask about any required field whose
value is not evident. On an update, leave every other field you were not asked to change as it is.

Show exactly what will be written, field by field, and say whether it creates a new issue or changes an existing
one. On an update, show the current value beside the new one for every field that would change. Jira is the single
source, and an edit nobody saw is worse than no edit.

Then ask with `AskUserQuestion`:

| Option | What happens |
|---|---|
| Publish to Jira | Written exactly as shown, and nothing more |
| Not yet, I want changes | The draft is kept, the changes are made, and it comes back for approval |

Four rules that do not bend:

- **Approval is an answer to that question.** A favourable remark while discussing wording is not permission to
  publish.
- **One approval covers one publication.** If anything changes after the yes, ask again.
- **Never write and ask in the same turn.** The write follows the answer. It never anticipates it.
- **A decline costs nothing.** Keep the draft, make the changes, come back. Nothing is written and nothing is lost.

## 8. Report

```
Ticket:   <KEY> <link>
Type:     <Story | Bug>
Mode:     <started from an idea | untangled | challenged>
Premise:  <confirmed | contradicted | untested>                             Story
          <reproduced on <sha> | reproduced differently | not reproduced>   Bug
Ran:      <nothing live, or what the premise test ran>
```

Then:

- **Open evidence**, each item, including any solution carried as a hypothesis.
- **Ready to plan**, or what is missing. Say it now rather than letting `/plan` stop on it:
  - a Story with no expected outcomes or no scope boundaries is not plannable;
  - a Bug with no expected behaviour, or with neither a reproduction nor a statement that it would not reproduce,
    is not plannable;
  - a Bug that would not reproduce plans as an investigation rather than as a fix, and says so.

Close with the next step: `/plan <KEY>` once the owner is satisfied.
