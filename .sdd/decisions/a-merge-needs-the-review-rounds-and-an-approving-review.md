# A merge needs the review rounds and an approving review

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**An independent agent reviews the draft in rounds. Then one approving review, from an automated reviewer or a person, is
needed to merge, and a person merges.** The pull request is squash-merged, with its title as the commit.

## Context

An author does not see what their own reasoning has explained away, and that holds for an agent. The repository has few
maintainers, so waiting for a particular person can stop the work.

## Alternatives considered

- **A person's review every time.** Few people know this code, and the rounds have read the change by then.
- **The rounds alone.** Nobody outside the change would have judged whether it is the right one.
- **Merge commits.** The title check would then not control what `master` says.

## Consequences

- Whoever merges owns the decision, because the next tag ships it.
- An approval is dismissed by a later push, so it is asked for last.
- The commits of a branch are folded into one, so the title carries the change.

## See Also

- [The handbook](../handbook.md#the-approving-review) for the approving review
- [The commit convention](../rules/commit-convention.md) for the title
