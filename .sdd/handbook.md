# Intent-led delivery

The working agreement for delivering change in this repository: four stages, who is accountable at each one,
what authorises moving between them, and what "done" means.

**Audience:** Product and Engineering.

This handbook records *agreements*. It does not record procedure. How a stage is actually carried out lives in
its command under [the commands directory](../.claude/commands/), and the conventions that constrain the work live in
[the rules](rules/). Where this handbook needs either, it links.

> [!NOTE]
> **A shared model**
>
> This is a working agreement, not a specification of this repository. Inspect it regularly and adapt it when
> evidence shows a better way. Changes to it are made through [`/improve`](#continuous-improvement).

---

## Contents

1. [Foundations](#foundations)
2. [The flow](#the-flow)
3. [Proportion](#proportion)
4. [Across the whole flow](#across-the-whole-flow)
5. [`/spec`](#spec)
6. [`/plan`](#plan)
7. [`/implement`](#implement)
8. [Merged, released and deployed](#merged-released-and-deployed)
9. [Continuous improvement](#continuous-improvement)
10. [Worked example](#worked-example)

---

## Foundations

### Every activity must contribute to Product value

Work must create Product value, or enable its safe and sustainable delivery. If an activity or an artifact does
neither, simplify it, automate it, or remove it.

This is the test every part of this process has to pass, including this handbook.

### Defer paperwork to AI

Use human attention for conversation, judgement, creativity and decisions. Give repeatable paperwork, formatting
and evidence assembly to AI, with people retaining supervision and accountability.

### Human thinking is the cornerstone

AI carries much of the mechanical workload, and that increases the need for human attention. Product and
Engineering supply context, challenge assumptions, resolve trade-offs, supervise execution and own the decisions.

### Working outcomes are the evidence

Specifications and plans guide delivery. A working increment demonstrates progress factually. Failures, test
results, incidents and logs are evidence too. They show where the Product or the delivery system
can improve, and they inform the next decision.

### Say how you know

A statement of fact carries how it was established, or it is marked as unverified. "The proxy answers a timeout with a
`504`" and "the proxy appears to answer a timeout with a `504`, read but not run" are different claims, and only one of
them is safe to plan against.

The habit is one question, asked of any factual claim before it is written down: **what would show this to be
wrong?** A claim nobody can answer that for is an assumption, and writing it as an assumption costs nothing.
Writing it as a fact costs whoever believes it.

This applies with most force to documentation, because it is the artifact nobody re-derives. A plausible,
well-formed, wrong sentence in a rule is believed by every reader after you.

### It is never too late to change

Before a change is merged, new information can reopen the ticket or the plan. Make the change visible, reassess
the affected decisions, and continue from the right point.

Once the change is merged, preserve the completed record. Handle a new change as a follow-up ticket.

### A live run touches production

A [live run](glossary.md#live-run) calls the deployed function or a Power BI endpoint, or pushes a release tag. A plan
names the live runs it needs before anything runs, and each one waits for a person's yes. One is worth it only when no
test and no earlier run answers the question.

### What is written here is public

Anyone can read this repository, its pull requests and its history. [What is never written here](rules/public-text.md)
binds every stage, and outranks every other rule.

---

## The flow

```text
/spec  ->  /plan  ->  /implement  ->  Merged, released and deployed
```

Four visible stages are enough. The work inside each stage stays proportional to the change's size, uncertainty
and risk.

| Stage | Purpose | Accountable |
|---|---|---|
| `/spec` | A need or a defect becomes a plannable ticket in Jira. Technical work skips this stage. | Product |
| `/plan` | Behaviour, approach and proof are agreed. Implementation is authorised. | Product and Engineering |
| `/implement` | The change is built, technically verified and documented under supervision, and reviewed. | Engineering |
| Merged, released and deployed | The change merges. When it changes the function, a tag releases it and the deploying repository picks the version up. The item closes. | Product decides, Engineering evidences |

> [!IMPORTANT]
> **A stage is not a command**
>
> A command exists only where a person needs to start repeatable work. What follows the merge has no command: a person
> tags the release and another repository deploys it, and closure is a Product decision.

[`/improve`](#continuous-improvement) belongs to no stage, and is available at every moment.

### What authorises each transition

| Transition | Condition |
|---|---|
| `/spec` to `/plan`, a Story | A Product Intent exists in Jira with expected outcomes and scope boundaries. |
| `/spec` to `/plan`, a Bug | A bug report exists in Jira with expected behaviour, and either a reproduction or an explicit statement that it would not reproduce. |
| Straight into `/plan`, a Task | None. Technical work has no `/spec` stage, and `/plan` weighs its value against the effort its investigation sizes, before setting the path. |
| `/plan` to `/implement` | The plan carries the confirmations its path and issue type require, and no question left open. |
| `/implement` to pull request | Checks pass, tests cover the change, affected documentation is updated and reviewed. |
| Pull request to merge | The review rounds are complete, and [the approving review](#the-approving-review) is given by an automated reviewer or a person. Deviations are resolved or accepted. `tests` and `text` are green on the head ([the gates](rules/gates.md)). |
| Merged to released | A person decides that everything merged since the last tag may run in production, and tags it. A change that touches only tests, CI or the process needs no tag. |
| Released to deployed | The deploying repository points at the new version and applies it. |
| To closed | The Definition of Done is satisfied for this change's risk profile. |

There is no Hotfix: an urgent change is a Story or a Bug taken first
([the decision](decisions/an-urgent-change-is-a-story-or-a-bug-taken-first.md)).

### The ticket's status follows the stage

The commands keep the ticket's status in step with the stage, one transition at a time
([the decision](decisions/the-tickets-status-follows-the-stage.md)):

| Stage | Status | Moved by |
|---|---|---|
| `/spec`, a Story or a Bug | Backlog | Nobody: it stays |
| `/plan` accepts the ticket | Ready | `/plan`, with the assignment |
| `/implement` accepts the plan | Implementing | `/implement`, with the assignment |
| The pull request is marked ready for the approving review | To review | `/implement`'s wrap-up |
| Reviewed, merged, deployed, tested, accepted | The statuses after it | People |
| Sent back a stage | Ready or Backlog | The command that sends it back |

A command finds the transition by the status it leads to, from the ones the ticket offers, never by a fixed id. A
ticket further back than the stage expects is stepped forward through each status in order. A move the ticket does
not offer is reported and does not stop the command, and a ticket already past the stage is left where it is. With
each move to Ready or Implementing, the command also assigns the ticket to the person running it, asking them first
when someone else holds it. These are the only Jira writes that need no approval: they record where the work is and
who holds it, and change nothing anyone wrote.

---

## Proportion

The work inside a stage scales with the change. There are three paths, and the path is **decided once at `/plan`
and recorded in the plan**, so the commands can act on it instead of each person interpreting it.

A change is **small** unless one of these holds, in which case it is at least **normal**:

- it changes the HTTP contract, a time limit or a log field
- it touches how a credential is handled
- it touches CI, the release or [a gate](rules/gates.md)
- it needs a live run
- a question was still open when planning finished

It is **high** when any of these also holds:

- the approach was not obvious and real alternatives were weighed
- it carries material operational risk: a leaked secret, a request that never ends, a broken caller
- it requires a coordinated change in another repository
- the ticket's open evidence has to be settled before the result can be trusted

What each path costs:

| | Small | Normal | High |
|---|---|---|---|
| Investigation | What the change touches | This repository | Widened beyond this repository: the one that deploys the proxy and the ones that call it |
| The plan | A short plan file, around a dozen lines | A plan document | A plan document, plus explicit discovery |
| Confirmations | Technical readiness alone | [Both, named and dated, unless it is a Task](#authorisation) | [Both, named and dated, unless it is a Task](#authorisation) |
| Question ledger | Only if a question arose | Always | Always, with what would close each |
| Increment checkpoints | None. It is one increment | At each boundary | At each boundary, and before the risky one |
| The report | Five lines, and what is not done | Full | Full, with the evidence for the risk |

Every path writes a plan file. The small one is short, but it exists, because three things have to be readable
before implementation starts: the path, the confirmation that authorises the work, and what the change touches. A
plan file is also the historical record of the delivery, and a small change is not exempt from having happened.

**The path decides how much scrutiny. The issue type decides whether Product is part of it.**

Product alignment is not asked for on the small path. For a Story or a Bug that is because the ticket already
carries it, and a change needing Product to agree something new is, by that fact, not small.

> [!IMPORTANT]
> **Coordination scales. Quality does not.**
>
> Every path carries the same obligations, and they are the ones in the [Definition of Done](#definition-of-done).
> Nothing there becomes optional on the small path. The small path is cheaper to coordinate, not cheaper to get
> wrong. Anything that reduces those obligations is not a path, it is a shortcut.

This is proportion, not urgency. An expedite changes when work is done. A path changes how much coordination it
carries. Urgency never buys a quality discount.

---

## Across the whole flow

AI contributes at every stage. Human attention moves toward context, supervision, trade-offs, decisions and
accountability.

| AI performs | People own |
|---|---|
| Challenge and draft the Product Intent or the bug report | Purpose, context and lived experience |
| Investigate options and capture the shared plan | Challenging assumptions and resolving trade-offs |
| Implement, test, document and review the change | Supervising execution and surfacing drift early |
| Assemble verification evidence | Product, technical and quality decisions |

---

## /spec

**Accountable: Product.** Procedure: [the `/spec` command](../.claude/commands/spec.md).

A need or a defect becomes a plannable ticket in Jira, which remains its single source. The Jira issue type
decides which, and it is ground truth rather than a hint.

| Type | Produces |
|---|---|
| Story (História) | A Product Intent |
| Bug (Problema) | A bug report |
| Task (Tarefa) | Nothing. Technical work has no `/spec` stage and enters at [`/plan`](#plan), where Engineering owns it |

### Where each thing belongs

| Source | Owns |
|---|---|
| Jira | Why the change matters, what should become true, its boundaries, its priority and its state |
| The plan | The agreed behaviour, the technical approach and the verification strategy |
| The product | What was actually delivered, proven by implementation and evidence |

### What a Product Intent is

A Product Intent explains what should improve, for whom, why it matters, and what better looks like. It states the
change and leaves the solution open, so the planning conversation has room to select the implementation.

| Field | Content |
|---|---|
| Context | What is happening now, to whom, and what supports that claim |
| Intent | What valuable change should become true |
| Expected outcomes | What observable result would demonstrate success |
| Scope boundaries | What is included, and what is explicitly excluded |
| Guardrails | Which important behaviours and qualities must remain reliable |
| Open evidence | Which assumptions or unknowns still need investigation |

An assumption may be labelled as such, and "not known yet" is a valid answer. Product owns the truth, the value,
the priority and the readiness to plan.

### What a bug report is

A bug report replaces an argument about whether the bug is real with something someone else can run, or, where
nobody could produce one, with a record of what was tried. Unlike a Product Intent it does not leave the solution
open, because what should happen is already settled. The open questions are what happens instead, and how to see
it for yourself.

| Field | Content |
|---|---|
| Observed behaviour | What happens today, in the words of whoever hit it |
| Expected behaviour | What should happen instead, and what says so |
| Reproduction | The steps, inputs and output, with the commit reproduced on, or an explicit statement that it would not reproduce |
| Impact | Who hits it, how often, what it costs, and what they do instead today |
| Regression window | Since when, and what places it there |
| Scope | This one occurrence, or the whole class of it |
| Guardrails | What must not change while fixing, including anything built on top of the broken behaviour |
| Open evidence | What could not be established, and the suspected cause carried as a hypothesis |

A reproduction runs offline: a failing test through `HandleAsync`. One that needs the deployed function or Power BI is
a live run: it says what it would call, and runs only with the person's yes.

Scope and guardrails are deliberately the same two fields a Product Intent carries, because they are what `/plan`
reads to know what it is allowed to change. A bug nobody could reproduce is still worth a ticket, and `/plan`
starts it as an investigation rather than as a fix.

> [!WARNING]
> **Jira must not become a second technical specification**
>
> A Product Intent that names a class, a header or a mechanism has chosen the solution before investigation.
> Record the named solution as a hypothesis for `/plan` to validate, and state the problem as the outcome. See the
> [worked example](#worked-example).
>
> A bug report is not caught by this. A reproduction names requests and inputs because that is what makes it
> runnable. What stays out is the suspected cause and the proposed fix, which are hypotheses for `/plan`.

---

## /plan

**Accountable: Product and Engineering.** Procedure: [the `/plan` command](../.claude/commands/plan.md).

One plan captures a focused Product and Engineering conversation, grounded in the ticket and the codebase. It
becomes the shared working agreement for delivery.

`/plan` starts the ticket's work in its own [worktree](glossary.md#ticket-worktree), which the stages after it keep
working in, so no session edits the [main folder](glossary.md#main-folder) other sessions share.

### The plan belongs to Engineering

The plan is an Engineering document carrying a Product-facing agreement at its head. Product reads and confirms
that agreement. Everything below it is Engineering detail, and neither section restates the other.

Where a technical constraint conflicts with the ticket, explaining that conflict in Product terms is the
engineer's responsibility.

Product leads Product decisions. Developers lead technical decisions. Trade-offs between the two are shared, and
the engineer carries the translation.

### Nothing is deferred

Every question raised while planning is recorded in the plan and closed there, each one carrying its resolution
and who decided it. A question is closed when it is answered, or when it is named as explicit discovery work with
the condition that closes it.

**An open question blocks approval.**

### Authorisation

Implementation is authorised by confirmations recorded in the plan, each with a name and a date:

- **Product alignment.** The agreed behaviour and trade-offs satisfy the ticket and honour its guardrails.
- **Technical readiness.** The approach is feasible and clear enough to implement and verify, with material risks
  understood.

Which are required is set by the [path](#proportion) and the issue type together, not by judgement at the time:

| | Small | Normal | High |
|---|---|---|---|
| **Story** or **Bug** | Technical readiness | Both | Both |
| **Task** | Technical readiness | Technical readiness | Technical readiness |

A Task carries no Product alignment on any path. It has no Product Intent, so there is no agreed behaviour for
Product to confirm, and the weighing of value against effort that `/plan` records stands in its place.

**Confirmations do not scale beyond the normal path.** What the high path adds is [investigation](#proportion).
Its four triggers are all evidence problems: a non-obvious approach, material operational risk, a coordinated
change in another repository, and open evidence that has to be settled before the result can be trusted. So the
repositories that deploy or call the proxy are read rather than assumed, and open evidence is settled before the plan
is confirmed.

Where discovery is the valuable next step, the plan says so explicitly.

> [!IMPORTANT]
> **Discovery is authorised to run, not to be built on**
>
> Confirming a plan that contains discovery work authorises the experiment, as the plan describes it. It cannot
> authorise implementing a result nobody has seen yet. When the discovery finishes, what it found comes back: to
> the engineer when the answer is technical, and to Product when it changes behaviour, scope or a guardrail. Work
> on that path resumes once the answer is recorded in the plan.

### A change across repositories

Each repository has [its own ticket and its own
plan](decisions/a-change-across-repositories-has-a-ticket-and-a-plan-in-each.md), linked to the others. Each plan
names the shared contract, the order of deployment, and how its side works with the other's old version, since the two
are never deployed at the same instant. A limit that spans them, such as a retry budget inside a timeout, is named
where the code that depends on it is, and its deployed value stays in Jira. Another repository is read, never changed
from here, and what a private one says stays out of this one.

### A plan expires as a source of truth

A plan captures design and intent at the time its item was implemented. The code keeps evolving afterwards, so a
released plan's file paths, names and described behaviour may no longer match the system.

The pull request that ships a plan moves it from [the plans directory](plans/) to [the released plans](released-plans/)
in its last commit, before it is marked ready for the approving review
([the decision](decisions/a-plan-is-filed-by-its-own-pull-request.md)). So `plans/` only ever holds work
that has not been merged. The folder means merged, and the tag says which version carries the change.

> [!CAUTION]
> **A released plan is a historical record, not a source of information**
>
> Plans are kept for history and are never updated after release. The one exception is a ticket that delivers more:
> `/implement` moves its plan back to `plans/` first. Consult one for context, never for current behaviour. Current
> behaviour lives in the code, in its comments, and in the [decisions](decisions/) and rules that explain why it is
> that way. This is also why several items touching one file do not reconcile their plans. Each plan records one
> delivery, and the code and its documentation are where the combined picture stays current.

---

## /implement

**Accountable: Engineering.** Procedure: [the `/implement` command](../.claude/commands/implement.md).

Once the plan is agreed, **Engineering owns execution**. AI performs the implementation work, and the developer
remains accountable for direction, safety and technical quality. The work continues in the
[worktree](glossary.md#ticket-worktree) `/plan` started.

**Product stays reachable throughout.** Not at scheduled checkpoints, which would reinstate the coordination the
paths exist to reduce, but on demand: an engineer who runs into a question about behaviour, scope or a guardrail
asks it and gets an answer, instead of guessing and letting review or production discover the guess later.

That is pull, not push. It costs Product nothing until somebody needs it, and it is the difference between a stage
and a hand-off.

### Supervision obligations

Supervision creates visible opportunities to compare reality with the plan, sustain alignment, and adapt early. A
human looks at each of these points.

| Checkpoint | What is inspected |
|---|---|
| Pre-flight | Branch, context, plan and constraints |
| Task boundaries | Progress at meaningful implementation increments |
| Deviation gate | Evidence that challenges an agreed choice |
| Verification | The test and quality evidence behind the claims, and the live runs that ran |
| Final review | The complete change before hand-off |

### What an increment is

An **increment** is the smallest part of a change that can be finished on its own: implemented, tested,
committed and looked at without waiting for the rest. The plan lists them in dependency order, and they reach
`master` together, in one pull request.

An increment is also the unit of supervision. `/implement` stops at each boundary, so increment size sets how
often a person sees progress. Too large and the supervision disappears. Too small and the reporting becomes noise
that nobody reads.

It is therefore not merely a commit that passes the tests. Prefer one that delivers **observable behaviour or a
piece of learning**: something a person can look at, or something that answers a question. Some increments can
offer neither, and that is fine where the plan says what the increment enables.

> [!IMPORTANT]
> **A tag releases all of `master`**
>
> Everything merged since the last tag ships with it. A pull request is merged only when what it carries may run in
> production as it is, which is why a ticket's increments land together.

### Documentation is part of the change

The engineer reviews the documentation against the delivered change, exactly as they review the tests. What each
audience is owed is defined in [documentation rules](rules/documentation.md).

> [!IMPORTANT]
> **This is the only route by which learning survives the item**
>
> Because a released plan carries no authority, documentation written during implementation is the only place
> where what was learned remains available. A change that leaves its documentation stale has lost that knowledge,
> whatever the plan still says.

### Deviations

| What changed | Example | Action |
|---|---|---|
| Local implementation detail | An equivalent project pattern, or a different task order. Ticket and behaviour intact. | **Continue.** Record it if useful. |
| Technical safety or feasibility | A hidden dependency, an ordering conflict, a material operational risk, a live run the plan did not name. | **Pause.** Engineering reassesses the approach. |
| Product meaning | Behaviour, scope, success criteria, a guardrail or a major trade-off must change. | **Revisit together.** Update the ticket and plan, then reconfirm. |

### The pull request is the implementation report

It names the ticket and links the plan, and explains outcome, verification, deviations, any change to a
[gate](rules/gates.md), and whether a tag and a deployment follow. It is
the evidence review and closure rely on, so it has to stand on its own.

Every pull request receives [an approving review](#the-approving-review). One that `/implement` opens is reviewed
before that, on the draft, by independent agents that did not write the change, in automated rounds. After each round
the implementing agent judges whether another is worth it, and once it is not, the pull request is offered for the
approving review with the developer's agreement. [The command](../.claude/commands/implement.md) sets the round from
which the developer decides whether to continue. A disagreement between a reviewing agent and the implementing agent
is settled by the developer, and the review goes on from there.

The `reviewer-agent`'s rounds do not replace the approving review. CI runs on every push, drafts included, and must be
green on the head to merge. Commit messages and the pull request title follow
[the commit convention](rules/commit-convention.md).

### The approving review

The approving review is given by an automated reviewer or by a person, and either one is enough. It is asked for once
the review rounds have ended and the plan is filed. It is never the author's own, and a later push dismisses it. It judges
whether the change delivers what the ticket asks, within its scope and guardrails, and whether the design is sound for
its context. Its text is public, so it follows [the public-text rule](rules/public-text.md#what-is-never-written-here).

A person makes the merge, whoever approved, and owns that decision, because the next tag ships it
([the decision](decisions/a-merge-needs-the-review-rounds-and-an-approving-review.md)).

---

## Merged, released and deployed

**Final decision: Product.** Engineering merges, releases and evidences the deployment. Product closes the item.

Three moments, each started by a person ([the decision](decisions/a-merge-deploys-nothing-and-a-tag-releases.md)):

| Moment | What happens | Who |
|---|---|---|
| Merged | `master` changes. Nothing is built or deployed | A person merges |
| Released | A `vX.Y.Z` tag runs the tests and publishes the source zip as a GitHub release, once | A person pushes the tag ([how](rules/dotnet.md#cutting-a-release)) |
| Deployed | The private Terraform pipeline is pointed at the new version and builds the function from that zip | A person, in the deploying repository |

A fix can be merged and never deployed, because two manual steps follow the merge. So the pull request says which of them
apply, and a ticket that changes what the zip holds is done once its version is deployed. One that changes only tests, CI
or the process is done at the merge.

Engineering owns technical quality and automated regression confidence, through [the gates](rules/gates.md). Manual
verification, including a live run, is reserved for checks where direct observation adds value beyond automation, and is
named in the plan.

### Definition of Done

Applied proportionately: "required" means required for this change's agreed risk profile.

**Verified**
- Implementation and technical verification are complete
- Relevant tests are updated and passing, and the style checks and the coverage gate are green
- Any agreed manual verification is complete, or explicitly not applicable

**Documented**
- Documentation is current for every affected audience, and engineer-reviewed against the change

**Reviewed**
- The review rounds and the approving review are complete
- The supervising developer's final review is complete
- Commits and the pull request title follow the commit convention
- Material deviations and blocking defects are resolved or accepted

**Deployed**
- The change is merged into `master`. When it changes what the zip holds, its version is released and deployed

**Closed**
- Product confirms the item is done and closes it

### The change boundary

Until closure, welcome learning and update the ticket or the plan openly. After Product closes the item, preserve
the completed delivery record, and capture a further Product change as a follow-up ticket.

Product validates the real-world outcome when meaningful evidence becomes available. That continues naturally after
the item closes.

---

## Continuous improvement

**Steward: Team Leader.** Procedure: [the `/improve` command](../.claude/commands/improve.md).

An improvement can concern Product, technology, quality, documentation, collaboration or this process.
Anyone can propose one anywhere in the flow, and a single clear sentence is enough.

Apply a useful and safe improvement as soon as it falls within the team's authority. Bring in the relevant human
decision when the change affects Product meaning, architecture, safety or another accountable area. Prefer
a small reversible improvement over ceremony.

Then encode it where it will shape future work automatically, in exactly one of four places:

| Mechanism | Use when |
|---|---|
| **Automation** | The behaviour is objective and repeatable, so a test, a check or a workflow step can enforce it |
| **Rule** | Future work needs a standing instruction, placed where the team and the AI will meet it |
| **Decision** | The choice reaches across the repository and carries real trade-offs worth recording with their context and consequences. One that protects a single place is explained in a comment there ([where the reasoning goes](decisions/README.md#where-the-reasoning-goes-instead)) |
| **Command** | AI behaviour should change at a specific stage |

Add only the smallest mechanism that makes an improvement last, and evolve or remove it once something better
exists. Obsolete guidance is deleted in the same change that supersedes it.

---

## Worked example

The distinction between a solution-led ticket and a Product Intent decides how much room the planning
conversation has. The example is illustrative.

### Before: a solution-led ticket

> **Raise the retry attempts from 4 to 8**

The title selects a setting and a value before investigation is complete. Whether the failures are of a kind a retry can
help, and whether the caller would still be waiting, are already decided. Jira has become a second technical
specification.

### After: a Product Intent

> **A short interruption of Power BI does not fail a query**

| Field | Content |
|---|---|
| Context | Some queries fail while Power BI is briefly unavailable, and the caller has to send them again by hand. |
| Intent | A query succeeds when Power BI comes back within the time the caller waits. |
| Expected outcomes | An interruption shorter than the caller's wait gives a successful answer. A longer one gives a clear error before the caller gives up. |
| Guardrails | A query the model rejects still fails at once. No answer arrives after the caller has gone. |
| Open evidence | How long the interruptions last, and which errors they produce. |

The outcome and the guardrails are preserved. The number of attempts becomes a hypothesis to validate rather than an
established answer. The plan stays free to select the best solution.

---

## The whole model in one sentence

AI accelerates the work. People own the meaning, the decisions and the consequences.

## See Also

- [SDD README](README.md) for the index of every process document and command
- [Rules](rules/) for the conventions that constrain plans, implementations and documentation
- [Decisions](decisions/) for why the system is the way it is
