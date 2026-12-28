# A plan is filed by its own pull request

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**The pull request that ships a plan moves it from `plans/` to `released-plans/` in its last commit, before it is marked
ready for the approving review.** The folder means merged. The tag says which version carries the change.

## Context

A plan is a working document until its change lands, and history after it. A merge here deploys nothing, so "after it"
could mean the merge or the tag.

## Alternatives considered

- **A separate pull request before each tag**, moving every plan it ships. One more pull request and review for each
  release, and the folder would lag behind `master` in between.

## Consequences

- It costs no extra review, and an approval is not dismissed by the move, because the move comes first.
- A plan in `released-plans/` may describe a change that no version carries yet.

## See Also

- [The handbook](../handbook.md#a-plan-expires-as-a-source-of-truth) for what a released plan is worth
