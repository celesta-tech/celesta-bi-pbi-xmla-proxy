# A pull request is tested on every push

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**Every push to a pull request, drafts included, runs the whole suite and the coverage gate.**

## Context

The suite used to run on the tag, after the merge. It takes about two minutes in CI, with the build.

## Alternatives considered

- **Running it at the approval only.** It saves nothing at this size, and a failure would arrive when the review is over.
- **Running it on the tag only.** A failure there is already on `master`.

## Consequences

- A failing test is seen on the push that caused it.
- The release still runs the suite, on the exact tree it ships.

## See Also

- [.NET](../rules/dotnet.md#the-coverage-gate) for running the same steps before a push
