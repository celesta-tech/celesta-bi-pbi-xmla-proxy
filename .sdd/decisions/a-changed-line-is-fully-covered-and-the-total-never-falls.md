# A changed line is fully covered and the total never falls

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**A pull request blocks when a changed line or branch of the function is not covered, or when the total goes under a
recorded minimum that only goes up.** There is no exclusion list. Duplication and mutation are not gated.

## Context

The code is small, and its risk is in the paths that run when something else fails: the time limit, the statuses, the
adapter. The suite missed those paths, and most of them were cheap to reach.

## Alternatives considered

- **A total alone.** A new untested path in a large change would barely move it.
- **Reading the report as it is.** diff-cover judges lines, so a changed condition with one side untested passed. The
  gate's own script marks such a line as not covered first.
- **Leaving out the ADOMD adapter.** A loopback stand-in covers it, and an excluded file is where the next change lands.
- **Exact decimals in the minimum.** Deleting covered lines would fail the gate.
- **A mutation or duplicate check.** More to maintain than this much code repays.

## Consequences

- A change to one of the few lines that cannot run has to remove it or make it reachable.
- The stand-in proves how the adapter treats an answer, not that Power BI sends it.
- Coverage shows that a line ran, not that a test would notice it breaking. The reviewer reads the assertions.

## See Also

- [.NET](../rules/dotnet.md#the-coverage-gate) for the steps
