# Which gates block, which warn and which rest on a person

- **Status:** Accepted
- **Date:** 2026-12-28
- **Ticket:** BI-813

## Decision

**The tests, the coverage, the code style, the title and the private-text check block. A change to a gate only warns: the
reviewer calls it out and the pull request's description lists it. What needs judgement rests on a person.** Local blocks keep an agent
from the actions a person takes, and never stand in for a GitHub setting.

## Context

Agents build this repository, with a person's account. A rule that is only written down is a request, so each way an
agent could do harm is matched with what stops it, from the strongest down: a setting, a required check, a local block, a
person.

## Alternatives considered

- **A required owner's approval for a change to a gate.** It would hold up ordinary work for a small team, and the change
  is already reviewed. A warning is enough.
- **Local blocks alone.** They match how a command is usually written, so another spelling gets past them.

## Consequences

- A weakened gate can be merged, if the person who merges ignores the warning.
- `gates.md` says how strong each gate is, and never more than is true.

## See Also

- [The gates](../rules/gates.md) for the list
