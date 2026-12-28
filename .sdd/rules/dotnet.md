# .NET

How the function is built, tested, secured and released.

---

## Build and test

Needs the .NET 8 SDK. Nothing else runs: the suite is offline.

```bash
# The whole suite, about a minute with the build
dotnet test -c Release
```

```bash
# One class
dotnet test -c Release --filter FullyQualifiedName~RetryTests
```

Most of the time goes into real retry waits. The tests run one at a time, because some replace the console output.

---

## Code

- Follow the code around the change. Add no abstraction, setting or dependency the plan does not name.
- **A caller reads the contract.** A header, a body field, a status code or a log field changes only when the plan says
  so, and [README.md](../../README.md) changes with it.
- **A retry ends before the caller gives up.** A change to the attempts, the delays or a timeout says in the plan how long
  the slowest request can take, and what the caller and the deployment allow.
- **Status codes come from the exception's type**, never from its message. Only the retry decision reads messages.

## Security

- No secret and no raw header in a log line or a response. A change that logs or returns something new has a test that
  shows what comes out.
- Everything in a request is untrusted.
- A defect with a security consequence is reported in Jira alone, never here ([public text](public-text.md)).

---

## Tests

- **Through `HandleAsync`**, with a fake connection, for everything the function decides. Never through reflection, and
  never by making a private member public.
- **Against the stand-in** (`TestInfrastructure/XmlaStandIn.cs`), for the adapter: the real ADOMD client talks to a server
  on the loopback address. Never a live endpoint.
- **Both sides of each rule**: the failure that is retried and the one beside it that is not, the length that is cut and
  the one that is not.
- **A bug fix starts with a test that fails** without the fix.
- **A test that pins a known defect says so** in a comment, so the ticket that fixes it knows to change the test.
- Assert what a caller or an operator sees: the status, the body, the header, the log line, the number of attempts.
- Input written elsewhere gets its own tests ([why, and which](../reference/testing-at-the-boundaries.md)).

---

## The coverage gate

Every changed line and branch of the function is covered, and the total never goes under
[the recorded minimum](../../.github/coverage-minimum), a whole percent of lines and branches together
([the decision](../decisions/a-changed-line-is-fully-covered-and-the-total-never-falls.md)). The `tests` job runs it on
every push, and any of the steps fails it. Run it before pushing a change to the code:

```bash
# 1. The suite, with coverage
rm -rf TestResults && dotnet test -c Release --collect "XPlat Code Coverage" --results-directory TestResults
```

```bash
# 2. The total against the minimum, and a copy of the report where a half-taken branch counts as not covered
python .github/scripts/check_coverage.py TestResults/*/coverage.cobertura.xml TestResults/changed-lines.xml
```

```bash
# 3. The changed lines against master, all covered. uvx does the same as pipx run --spec
pipx run --spec diff-cover==9.7.1 diff-cover TestResults/changed-lines.xml --compare-branch origin/master --fail-under 100
```

- **There is no exclusion list**, and no attribute that hides code from the report.
- **The minimum only goes up.** A change that raises the total to a higher whole percent raises the minimum with it.
- **Three branches and one line of `Function.cs` cannot run.** A change to one of those lines removes the dead code or
  makes it reachable.

---

## Cutting a release

A person does this, never an agent. It is a [live run](../glossary.md#live-run).

1. Read the titles merged since the last tag. All of `master` ships, so all of it may run in production.
2. Choose the version from them ([what the type does to the
   version](commit-convention.md#what-the-type-does-to-the-version)).
3. Tag `master` and push the tag. [The release workflow](../../.github/workflows/release.yml) runs the tests and publishes
   the zip once. A version that failed or was wrong is followed by a new one, never replaced.
4. Point the deploying repository at the new version, through its own process.

---

## See Also

- [Project structure](project-structure.md) for where code and tests go
- [The gates](gates.md) for what blocks a merge
