# The ticket's status follows the stage

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**The commands move the ticket to the status of its stage, one transition at a time, and assign it.** `/plan` moves it to
Ready, `/implement` to Implementing, and to To review once the pull request is ready. The statuses after that are for
people.

## Context

The project's workflow does not let a ticket jump from any status to any other, and its transitions can change.

## Alternatives considered

- **Leaving the ticket alone.** The board would stop saying where the work is, and people would move tickets by hand to
  match what the commands already know.

## Consequences

- A command finds a transition by the status it leads to, never by a fixed id. A move the ticket does not offer is
  reported, and does not stop the command.
- These are the only Jira writes that need no approval.

## See Also

- [The handbook](../handbook.md#the-tickets-status-follows-the-stage) for the table
