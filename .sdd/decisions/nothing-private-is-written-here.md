# Nothing private is written here

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**The repository stays public, and a rule says what is never written in it.** Text with a recognisable private shape is
refused before a push, with CI behind it. What has no shape is for the reviewer and the person who merges.

## Context

A delivery process writes a lot: plans, decisions, review comments. In a public repository every one of them can be read
by anyone, and a deleted line stays in the history.

## Alternatives considered

- **Making the repository private.** The process can be written in general terms, and the evidence kept in Jira.
- **A check in CI alone.** Text is already public by the time CI reads it.
- **An existing secret scanner.** Those look for credentials, and GitHub's already runs here. The rule also needs
  addresses, hostnames and project IDs, which is five patterns.
- **A list of exceptions for the check.** It would be a way around it. Harmless text takes a placeholder instead.

## Consequences

- Evidence read in a private repository is cited without its details, so a reader without access cannot check it.
- The check misses names, incidents and IDs that read as ordinary words, and it can refuse harmless text.

## See Also

- [Public text](../rules/public-text.md) for the rule and the check
