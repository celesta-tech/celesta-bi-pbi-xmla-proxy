# Glossary

The vocabulary of this repository and of its development process, one definition per term. Use the term defined here, and
do not introduce a synonym for one that has an entry. A term that is missing and matters is added here, not defined in
passing.

---

## The proxy

### XMLA

XML for Analysis, the protocol Power BI answers queries over at a workspace's XMLA endpoint.

### ADOMD

ADOMD.NET, Microsoft's client library for XMLA. Only `Xmla/` uses it ([project structure](rules/project-structure.md)).

### DAX

The query language the caller sends and the model runs.

### Semantic model

What a query runs against, named by the `x-pbi-dataset-name` header. Power BI's API and older text call it a dataset.

### Impersonated user

The user a query runs as, from `impersonatedUserName` in the body. It reaches XMLA as `EffectiveUserName`, so the model's
row-level security applies to that user.

### Transient failure

A failure that may not happen again: a timeout, a socket or IO error, a dependency's cancellation, or a status or message
on the retry lists. Only these are retried ([README](../README.md#retry-behaviour)).

### Retry budget

The longest a request can spend on attempts and delays together. It has to end before the caller, or the deployment's
timeout, gives up ([.NET](rules/dotnet.md#code)).

### Phase

The step of a request a log line belongs to, in its `phase` field ([README](../README.md#structured-logging)).

### Stand-in

The loopback server that answers the real ADOMD client in the tests
([what it proves](reference/testing-at-the-boundaries.md#what-the-stand-in-proves)).

### Release zip

The source archive a tag publishes and the deployment builds from
([what it holds](rules/project-structure.md#what-the-release-zip-holds)).

### Merged, released, deployed

Three moments: `master` changes, a tag publishes the zip, another repository deploys it
([the handbook](handbook.md#merged-released-and-deployed)).

### Live run

Anything that calls the deployed function or a Power BI endpoint, or pushes a release tag. It runs only as a plan
names it, with a person's yes ([the handbook](handbook.md#a-live-run-touches-production)).

---

## The process

### Product Intent

What a Story says should become true and why it is worth doing, leaving the solution open
([the handbook](handbook.md#what-a-product-intent-is)).

### Bug report

What a Bug says happens, what should happen instead, and how to see it for yourself
([the handbook](handbook.md#what-a-bug-report-is)).

### Guardrail

A behaviour or quality a ticket says must stay reliable while it is delivered, such as a rejected query failing at once.

### Open evidence

An assumption or unknown a ticket names that still needs investigating, carried into `/plan` as a hypothesis.

### Path

How much coordination a change carries, small, normal or high, decided once at `/plan` and recorded in the plan
([the handbook](handbook.md#proportion)).

### Plan, and released plan

The Engineering document that carries a change's agreement, approach and proof. It is in `plans/` until the pull request
that ships it moves it to `released-plans/`, where it is history and never a source of current behaviour
([the handbook](handbook.md#a-plan-expires-as-a-source-of-truth)).

### Confirmation

A named and dated line in a plan, Product alignment or Technical readiness, that authorises its implementation
([the handbook](handbook.md#authorisation)).

### Discovery

Work a plan names to settle a question by experiment, with the condition that closes it.

### Increment

The smallest part of a change that can be finished on its own ([the handbook](handbook.md#what-an-increment-is)).

### Deviation

A difference between the agreed plan and what implementation finds ([the handbook](handbook.md#deviations)).

### Gate

A check, a setting or a person that stops a mistake ([the gates](rules/gates.md)).

### Review round

One pass of the independent `reviewer-agent` over a draft pull request. The rounds come before the approving review and do
not replace it ([the handbook](handbook.md#the-pull-request-is-the-implementation-report)).

### Approving review

The one review a pull request needs before it merges, from an automated reviewer or a person
([the handbook](handbook.md#the-approving-review)).

### Main folder

This repository's main checkout, which every session shares. No session edits a file in it.

### Ticket worktree

`.claude/worktrees/<KEY>` under the main folder, the git worktree a ticket's work happens in, on a branch named `<KEY>`
([the commit convention](rules/commit-convention.md#the-ticket-branch-and-its-worktree)).

---

## See Also

- [The handbook](handbook.md) for the process these terms belong to
- [Rules](rules/) for the conventions that use them
