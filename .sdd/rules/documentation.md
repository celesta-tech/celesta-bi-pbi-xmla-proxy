# Documentation rules

What each audience is owed, where their documentation lives, and the conventions every document follows.

Applies to Markdown and to the comments in the code, the scripts and the workflows. All are documentation, and all are
part of the change that affects them. Everything here is public, so [what is never written here](public-text.md) comes
first.

---

## Documentation is part of the change

If a change to code, configuration or behaviour makes a document inaccurate, updating that document is part of
that change. It is not follow-up work, and it is not a separate ticket.

[The handbook](../handbook.md#implement) explains why this carries more weight here than it does elsewhere: a
released plan holds no authority, so documentation written during implementation is the only place where what was
learned stays available.

### Finding what a change made stale

Documentation sits next to what it describes, which makes the affected set derivable rather than remembered. For
every changed file, check in this order:

1. Its own XML comments, and those of the interface it implements.
2. [README.md](../../README.md), section by section: the required headers, the request body, the response, the status
   codes, the log fields and phases, the retry variables, the release and the runtime contract.
3. [The .NET rule](dotnet.md), when the way tests run, the coverage gate or the release changed.
4. [The gates](gates.md), when a check, a hook, the settings file or a GitHub setting changed.
5. [Project structure](project-structure.md), when a file or folder at the root was added, or the zip changed.
6. [Decisions](../decisions/), when the change contradicts a recorded one. Supersede it rather than editing history,
   and give the new choice a record only when it still [reaches across the
   repository](../decisions/README.md#when-a-decision-needs-a-record); otherwise mark the old one `Obsolete` and
   explain the new choice where its code is. A record whose names went stale while its choice holds is corrected in
   place, not superseded.

---

## The audiences

Each document targets exactly one audience, and links to the others rather than repeating them.

| Audience | Reads | Is owed |
|---|---|---|
| **Developer** | `CLAUDE.md`, the rules, the comments in the code | How to work here, how to test, and the traps that are not visible from the code |
| **Caller** | `README.md` | The HTTP contract: what to send, what comes back, and what each status means |
| **Operator** | `README.md` | What the function logs, how the retries are tuned, how a version is released |

### The comments in the code

- A type or member's XML comment says what it is for and what its callers can rely on.
- A comment inside a method explains intent, a constraint, or a dependency's behaviour, never what the line does.
  Comment the reason a non-obvious approach was chosen, the constraint that forces it, or the trap a simpler version would
  fall into.
- A choice that protects one place is explained in a comment there. A choice that constrains several places links
  to its [decision record](../decisions/README.md#where-the-reasoning-goes-instead) by its path.
- A comment a change adds or rewrites does not point at a plan for its reasoning: a released plan is history, and
  its reasoning may no longer hold.

---

## Never repeat, always link

Two copies of one definition become two conflicting definitions. Every document says its own thing once and links
for the rest.

| Document | Says | Links for |
|---|---|---|
| A rule | What to do | Why, in the decision that justifies it |
| A decision | Why it is this way | The rule it produced, and the code describing today's behaviour |
| [The glossary](../glossary.md) | What a term means | The rule, decision or code that acts on it |
| [The handbook](../handbook.md) | The process agreements | The command that carries out each stage |

The glossary is authoritative for vocabulary. Use the term it defines, and do not introduce a synonym for a term
that already has an entry. If a term is missing and matters, add it there rather than defining it in passing.

---

## Markdown conventions

GitHub-Flavored Markdown throughout. Every document must render correctly on GitHub with no extra tooling.

### Callouts

Use GFM callouts exclusively. Never a plain blockquote or a `> ⚠️` improvisation, except to quote a ticket or a
message word for word.

| Callout | Use for |
|---|---|
| `[!NOTE]` | Supplementary information worth being aware of |
| `[!TIP]` | Helpful advice or a recommended approach |
| `[!IMPORTANT]` | Information critical to using the thing correctly |
| `[!WARNING]` | Risk of data loss, exposure, production touched, or silent misbehaviour |
| `[!CAUTION]` | An action that is hard to reverse |

A callout carries a short bold title on its own line, then a blank `>`, then the body. The title says what the
callout is about, and does not double as the first half of a sentence the body finishes.

```markdown
> [!NOTE]
> **The last delay repeats**
>
> When there are more attempts than delays, the last delay is used again.
```

### Links

Use named references, never a bare path as the link text.

- Good: `[Project structure](project-structure.md)`
- Bad: `[project-structure.md](project-structure.md)`

Cross-link related documents in both directions: a rule and its decision, a term and the rule that acts on it.
Mutual links are what allow each document to say its own thing once.

### See Also

When an entire section would say nothing beyond "see X for Y", make it a `## See Also` list instead of a paragraph.
A section that adds real content before pointing elsewhere stays prose.

### Commands and code

A command presented as a step to take gets its own fenced block, tagged with its shell, preceded by a one-line
comment saying what it does. A command mentioned in passing stays an inline code span.

```bash
# The whole suite, as CI runs it
dotnet test -c Release
```

Every code example carries a leading comment describing what it demonstrates.

### Structure

Use `---` between major sections in a long document. Prefer a table over a list when entries share a shape, and a
list over a table when they do not.

> [!WARNING]
> **Never add a `README.md` under `docs/` or `.github/`**
>
> GitHub takes a repository's landing page from three special-cased locations: the root, `docs/` and `.github/`,
> with `.github/` winning over the root. A `README.md` in either directory silently replaces the project's front
> page.

---

## Prose

### State the fact, let the evidence carry it

Avoid amplifying qualifiers: genuinely, fully, clearly, obviously, truly, completely. They add nothing the plain
claim does not already state, and they read as emphasis standing in for evidence.

- Good: `Confirmed by the suite: 56 tests, all passing.`
- Bad: `Clearly confirmed working perfectly.`

### Do not use the em dash

Never stitch two clauses together with an em dash. Write two sentences, or use a colon where one half introduces
the other.

- Good: `The plan records one delivery. The code carries the combined picture.`
- Bad: the same two clauses joined by an em dash in place of the full stop.

### Describe the outcome, not only the defect

Where both are accurate, prefer what now works over what was broken, and product language over internal
mechanics. This does not apply where naming the defect precisely matters more, such as an incident report or a
root-cause analysis. There, say plainly what broke.

---

## Documents written before these conventions

`README.md` and the comments written before this process break some of these conventions: an em dash, a long line. A
change to one follows the conventions in the lines it writes, and is not responsible for the rest of the file.

---

## What not to document

- Behaviour that is obvious from a well-named type or member.
- Anything a released plan already records. A plan is history, and copying from one propagates a claim nobody is
  maintaining.
- **How the code came to be the way it is.** A file that moved, a field renamed, a method split: the reader
  meets the current name and is owed nothing more. Where the past is still load-bearing, say what holds today and
  why, not the change that created it.
- Temporary state, in-progress work, or task context. That belongs to the ticket and the plan.
- A deployed value or a figure that lives authoritatively somewhere else.

---

## Documentation stays in this repository

All documentation is plain Markdown inside the repository, or a comment in the code, never a wiki or
an external tool. That is what keeps it equally available to a person reading a checkout and to an agent working in
one.

---

## See Also

- [Project structure](project-structure.md) for the layout this documentation attaches to
- [The handbook](../handbook.md) for when documentation is written and who reviews it
- [Glossary](../glossary.md) for the vocabulary these documents use
