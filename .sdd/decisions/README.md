# Decisions

Why the system is the way it is: the choices that reach across this repository, and those its process rests on.

A decision record explains a choice that was made, the alternatives that were rejected, and what a future team
would need to know before reversing it. It never describes current behaviour: that is the job of the code and its
comments, which a record complements rather than replaces.

Records are never deleted. When a decision is reversed, the old record is marked `Superseded by <slug>` and a new
one is written, if the new choice meets [the bar](#when-a-decision-needs-a-record) in its own right; otherwise the
old record is marked `Obsolete`, with a link to where the new choice is explained. A record whose names or paths
went stale while its choice still holds is corrected in place: superseding is for a reversed choice, not a reworded
one. A record marked `Superseded` or `Obsolete` stays in this folder and keeps its line in the index below, marked
the same way.

## The header

Every record opens with the same three fields, as a list:

```markdown
# <the decision, as a statement>

- **Status:** Accepted, `Superseded by <slug>`, or `Obsolete`, moved to [<path>](<path>)
- **Date:** `YYYY-MM-DD`, or the date of the delivery that made the choice where it predates the record
- **Ticket:** the key, or what stands in for one
```

A list, not three consecutive lines. Markdown folds consecutive lines into one paragraph, so
`**Status:** ... **Date:** ...` renders on a single line and the fields run together.

The file is named for the decision, as a short sentence in kebab case: `a-merge-deploys-nothing-and-a-tag-releases.md`,
never the ticket's key. One decision per file, with its line added to the index below in the same change: the
commands and `CLAUDE.md` read the index, not the folder, so a record missing from it is not found.

---

## When a decision needs a record

Write one when the choice **reaches across the repository**, constraining code beyond the place that implements it,
and it also:

- is hard to reverse, or
- carries trade-offs that were not obvious, or
- would confuse a future contributor who does not have the original context.

A choice with no interesting alternative is a convention, not a decision. It belongs in [the rules](../rules/).

### Where the reasoning goes instead

A choice that meets the second test but not the first is still worth explaining, closer to the code it protects,
where the person about to change that code will read it.

| The choice constrains | Its reasoning lives in |
|---|---|
| Code beyond the place that implements it, across the repository | A record here |
| One class, script or workflow | A comment beside the code it protects |
| Nothing any more, once the feature has shipped | The plan that delivered it, and nowhere else |

### When it does not

**A record can be asked for. It cannot be imposed.**

Some choices are settled by preference, or by something outside this repository entirely: a naming convention, a
house style, a decision another team already made and we follow. Writing a rationale for one of those produces a
document arguing for something nobody chose on the merits, and a future reader learns nothing from it.

Record the convention as a rule and leave it there. If someone later asks why, that is the moment to find out
whether there was a reason worth writing down.

---

## The records

| Decision | Summary |
|---|---|
| [A merge deploys nothing and a tag releases](a-merge-deploys-nothing-and-a-tag-releases.md) | Why merged, released and deployed are three moments, each started by a person, the last in another repository. |
| [A plan is filed by its own pull request](a-plan-is-filed-by-its-own-pull-request.md) | Why a plan moves to the released plans before the approving review, and not at the tag. |
| [Nothing private is written here](nothing-private-is-written-here.md) | Why the repository stays public, with a rule and a check on what it may say. |
| [A pull request is tested on every push](a-pull-request-is-tested-on-every-push.md) | Why the suite does not wait for the approval or the tag. |
| [A merge needs the review rounds and an approving review](a-merge-needs-the-review-rounds-and-an-approving-review.md) | Why an automated reviewer or a person approves, and a person merges. |
| [A change across repositories has a ticket and a plan in each](a-change-across-repositories-has-a-ticket-and-a-plan-in-each.md) | Why the tickets are linked rather than shared. |
| [An urgent change is a Story or a Bug taken first](an-urgent-change-is-a-story-or-a-bug-taken-first.md) | Why there is no urgent issue type, path or release. |
| [The ticket's status follows the stage](the-tickets-status-follows-the-stage.md) | Why the commands move the ticket, one transition at a time. |
| [A changed line is fully covered and the total never falls](a-changed-line-is-fully-covered-and-the-total-never-falls.md) | Why coverage blocks, counts branches and has no exclusion list, and why duplication and mutation are not gated. |
| [Which gates block, which warn and which rest on a person](which-gates-block-which-warn-and-which-rest-on-a-person.md) | Why a change to a gate is announced and not blocked, and why the local blocks never stand alone. |

---

## See Also

- [Rules](../rules/) for the conventions these decisions produced
- [The handbook](../handbook.md#continuous-improvement) for how a new decision gets recorded
