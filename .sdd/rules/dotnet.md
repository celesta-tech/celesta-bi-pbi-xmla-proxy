# .NET

How the function and the scripts around it are styled, built, tested, secured and released.

---

## Build and test

Needs the .NET 8 SDK. Nothing else runs: the suite is offline.

```bash
# The whole suite, with the build
dotnet test -c Release
```

```bash
# One class
dotnet test -c Release --filter FullyQualifiedName~TimeLimitTests
```

Most of the time goes into tests that wait for a time limit. They run one at a time, because some replace the console
output.

---

## Code

- Follow the code around the change. Add no abstraction, setting or dependency the plan does not name.
- **A caller reads the contract.** A header, a body field, a status code or a log field changes only when the plan says
  so, and [README.md](../../README.md) changes with it.
- **The function tries once.** Retrying is the caller's, which knows how long it can wait.
- **A request ends before the caller gives up.** A change to [the time limit](../glossary.md#time-limit) says in the plan
  how long the slowest request can take, and names the limits of the caller and the deployment. Their values stay in Jira
  ([public text](public-text.md)).
- **A call to Power BI runs inside the time limit**, never on the thread of the request. No setting of the client ends
  every hang.
- **Status codes come from the exception's type**, never from its message.

## Code style

The `tests` job checks it on every push, with the versions below, and any finding fails it. The C# rules are in
[`.editorconfig`](../../.editorconfig), the scripts' in [`ruff.toml`](../../.github/scripts/ruff.toml).

```bash
# The format of the C# code. Without --verify-no-changes it fixes it
dotnet format celesta-bi-pbi-xmla-proxy.sln --verify-no-changes
```

```bash
# The SDK's analyzers and xunit's, with every finding an error
dotnet build -c Release --no-incremental -warnaserror -p:AnalysisMode=Recommended -p:NuGetAudit=false
```

```bash
# The scripts: lint, then format. pipx run does the same as uvx
uvx ruff@0.14.5 check .github/scripts && uvx ruff@0.14.5 format --check .github/scripts
```

```bash
# The workflows. In Git Bash on Windows, put MSYS_NO_PATHCONV=1 before it
docker run --rm -v "$PWD:/repo" -w /repo rhysd/actionlint:1.7.8 -color=false
```

```bash
# No test is skipped or left where the runner does not look
python .github/scripts/check_tests.py
```

- **An advisory on a package is not a finding.** `NuGetAudit=false` leaves it to `dotnet test`, which prints it as a warning
  ([the gates](gates.md#what-warns)).
- **Fix the finding.** When the fix would change what the code does, suppress that one line, naming the rule and the
  reason: `#pragma warning disable <rule> // <reason>`, restored on the next line, or `# noqa: <rule> - <reason>`.
- **A rule is switched off for a file or a folder only in the two configuration files**, with its reason above it.
- CI uses the .NET SDK `8.0.425`. A newer one runs the same set of rules, but its formatter can differ.

## Security

- No secret and no raw header in a log line or a response. A change that logs or returns something new has a test that
  shows what comes out.
- **A log line is written by `RequestLog` alone**, which takes the addresses out. An exception's message goes to the log
  or the response only through its `MessageOf`.
- Everything in a request is untrusted.
- A defect with a security consequence is reported in Jira alone, and fixed as [a security
  fix](public-text.md#a-security-fix).

---

## Tests

- **Through `HandleAsync`**, with a fake connection, for everything the function decides. Never through reflection, and
  never by making a private member public.
- **Against the stand-in** (`TestInfrastructure/XmlaStandIn.cs`), for the adapter: the real ADOMD client talks to a server
  on the loopback address. Never a live endpoint.
- **Both sides of each rule**: the failure that is a `502` and the one beside it that is a `400`, the length that is cut
  and the one that is not.
- **A bug fix starts with a test that fails** without the fix. [A security fix](public-text.md#a-security-fix) does too, and
  its test is named for what the code now does.
- **A test that pins a known defect says so** in a comment, so the ticket that fixes it knows to change the test.
  Never one with a security consequence: that is reported, not pinned.
- Assert what a caller or an operator sees: the status, the body, the header, the log line, the time it took.
- **The name says the behaviour**, in words joined by underscores: `Throttled_connection_is_tried_once_and_returns_502`.
- **It fails when the behaviour it names is wrong.** A test that only runs the code proves nothing.
- **Never skipped**, and never on another framework: xunit here, `unittest` for the scripts, in a `test_*.py` beside
  each one.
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
- **Every line and branch of the function's own code runs in the suite.** What is not covered is generated by the
  framework.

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
