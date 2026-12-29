# A merge deploys nothing and a tag releases

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**Merged, released and deployed are three moments, each started by a person.** A merge changes `master`. A `vX.Y.Z` tag
runs the tests and publishes the source zip as a GitHub release, once. The repository that deploys the function chooses
the version and builds from that zip.

## Context

The release and the deployment worked this way before the process did. The process had to say so, because a ticket is
easily thought done at the merge when nothing a caller sees has changed yet.

## Alternatives considered

- **A release pull request that computes the version and files the plans.** It would change how this repository releases,
  for one release so far.
- **Deploying from the merge.** The function's settings live with its deployment, in another repository.

## Consequences

- Two manual steps follow a merge, so a fix can be merged and never deployed. The pull request says which steps apply.
- A tag releases everything merged since the last one, so nothing merges that may not run in production.
- A ticket that changes what the zip holds is done once its version is deployed. Any other is done at the merge.

## See Also

- [The handbook](../handbook.md#merged-released-and-deployed) for the three moments
- [.NET](../rules/dotnet.md#cutting-a-release) for how a release is cut
