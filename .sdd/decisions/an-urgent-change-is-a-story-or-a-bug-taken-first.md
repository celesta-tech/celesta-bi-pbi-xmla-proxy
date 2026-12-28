# An urgent change is a Story or a Bug taken first

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**There is no urgent issue type, no shorter path and no separate release.** An urgent change is a Story or a Bug that is
taken before the others.

## Context

Urgency changes when work is done. The risk of a change does not fall because it is urgent.

## Alternatives considered

- **An urgent type with its own branch and release.** A tag on `master` already releases in minutes.

## Consequences

- An urgent change on the small path is a short plan, one confirmation and one approving review.
- What is merged and unreleased ships with it, so `master` stays fit to run.

## See Also

- [The handbook](../handbook.md#proportion) for the paths
