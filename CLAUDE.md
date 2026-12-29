# CLAUDE.md

Guidance for Claude Code in this repository: a small .NET function that runs DAX queries against Power BI over XMLA. A tag
releases it, and another repository deploys it.

**This repository is public.** Read [what is never written here](.sdd/rules/public-text.md) before writing anything, a
commit message included.

## Before any task

Read every file under [the rules](.sdd/rules/). They take precedence over general defaults, and
[the index](.sdd/rules/README.md) says how they rank against each other. A subagent defined under
[the agents directory](.claude/agents/) reads what its definition names instead.

Also read [the glossary](.sdd/glossary.md) for the vocabulary, and [the decisions index](.sdd/decisions/README.md) so you
know which behaviour is a recorded choice rather than an accident.

This file stays short. Anything normative belongs in the rules.

## How work enters

Work flows through `/spec`, `/plan` and `/implement`, then it is merged, released and deployed. The Jira issue type
decides where it enters ([the handbook](.sdd/handbook.md#the-flow)). `/plan` needs a ticket ready for it, `/implement`
a plan with the confirmations its path and issue type require and no open question. Both refuse otherwise, and no
confirmation is yours to write.

## What you may run

`dotnet test -c Release` is offline and always allowed. Before pushing a change to the code, run
[the style checks](.sdd/rules/dotnet.md#code-style) and [the coverage gate](.sdd/rules/dotnet.md#the-coverage-gate).

[The gates](.sdd/rules/gates.md) keep some actions from you: merging, approving, pushing to `master`, a forced push, a
tag, a release, a workflow dispatch, a repository setting, `gcloud`. Never look for another way to take one. Ask the
person.

A new clone needs its push hook switched on once: `git config core.hooksPath .github/hooks`. A session started here does
it by itself.
