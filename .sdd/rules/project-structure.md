# Project structure

Where things live, and what may be added where.

---

## Layout

```text
Function.cs                         the function: the HTTP contract, the retries, the status codes, the logs
Xmla/                               the seam around the ADOMD client: interfaces, the adapter, our exceptions
celesta-bi-pbi-xmla-proxy.csproj    the one project the release ships
celesta-bi-pbi-xmla-proxy.sln       the function and its tests, for local builds
celesta-bi-pbi-xmla-proxy.Tests/    the suite
  TestInfrastructure/               the fake connection, the XMLA stand-in, the request builder
.editorconfig                       the C# style, and which analyzer rules do not apply where
README.md                           what a caller and an operator read
.github/workflows/                  ci.yml (tests), text.yml (title and private text), release.yml (on a tag)
.github/scripts/                    the checks those workflows run, each with its test beside it, and their ruff.toml
.github/hooks/                      the push hook
.github/coverage-minimum            the total coverage no change may go under
.sdd/                               the development process: handbook, rules, decisions, glossary, plans
.claude/                            commands, agents and settings; worktrees/<KEY>, each ticket's worktree, untracked
CLAUDE.md                           Claude Code's entry point, which delegates to .sdd/
```

---

## Where something goes

- **ADOMD stays behind `Xmla/`.** `Function.cs` sees the interfaces and our exceptions, never an ADOMD type, because
  ADOMD's exceptions cannot be constructed in a test. The adapter translates them at the boundary.
- **A test goes in the test class of the behaviour it covers.** What several classes need goes in `TestInfrastructure/`.
- **A check CI runs is a script** in `.github/scripts/`, in Python's standard library, with its test beside it. The
  runner has Python, and a check in C# would need a third project.

## What the release zip holds

Every tracked file, except what `release.yml` excludes: the tests, the `.sln`, `.github/`, `.sdd/`, `.claude/`,
`CLAUDE.md` and `.editorconfig`. `.gcloudignore` keeps the tests and the process files out of a deployment from a checkout.

> [!WARNING]
> **The zip's root holds exactly one `.csproj`**
>
> The buildpack that builds the function stops when it finds a second one. A new project, or a new file or folder at the
> root that the function does not need, is excluded in `release.yml` and in `.gcloudignore` in the same change.

```bash
# The files a tag would ship: release.yml's own git archive command, listed instead of zipped
git archive --format=tar HEAD -- . ':(exclude)celesta-bi-pbi-xmla-proxy.Tests' ':(exclude)*.sln' ':(exclude).github' \
  ':(exclude).sdd' ':(exclude).claude' ':(exclude)CLAUDE.md' ':(exclude).editorconfig' | tar -t
```

---

## See Also

- [.NET](dotnet.md) for the code, the tests and the release
- [Commit convention](commit-convention.md#scope) for the scopes this layout gives
