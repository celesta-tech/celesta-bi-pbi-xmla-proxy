# A change across repositories has a ticket and a plan in each

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**Each repository a change touches has its own ticket and its own plan, linked to the others.** Each plan names the shared
contract, the order of deployment, and how its side works with the other's old version.

## Context

Another repository calls the proxy and another deploys it. A change to a header, a status or a timeout often needs a
change in one of them, and they are never deployed at the same instant.

## Alternatives considered

- **One ticket with a plan in each repository.** Its status could not say that one side is deployed and the other is
  still in review.

## Consequences

- Each ticket has one status and one plan.
- A limit that spans repositories is named where the code that depends on it is, and its deployed value stays in Jira.
- What a private repository says stays out of the plan here.

## See Also

- [The handbook](../handbook.md#a-change-across-repositories) for what each plan says
