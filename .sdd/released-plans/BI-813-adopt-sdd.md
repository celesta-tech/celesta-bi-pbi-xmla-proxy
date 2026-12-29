# BI-813: Adopt a spec-driven delivery process

> [!NOTE]
> **Historical record once released**
>
> Not a source of truth for current behaviour.

Path: high
Because: real alternatives were weighed for when a plan is filed in a repository whose merge deploys nothing, how a pull
request is tested and how its coverage is enforced, how much process text a repository this small carries, what a
public repository's plans may say, and what stops an agent from doing harm (Q3 to Q8, Q10, Q12). Widened
investigation, which is what the path buys: the repository that deploys this proxy and the function that calls it were read as well as this
one.

Ticket: BI-813 (Task, read from Jira on 2026-12-28).

This repository is public, so this plan keeps to the rule it introduces (Q3). Evidence read in a private repository is
marked as such, without its details. This repository was read at `master` `7b61b10`.

## Agreement

### Behaviour

After this change the repository carries one delivery process of its own, written for a small .NET function that is
released by a tag and deployed from another repository:

- `.sdd/` holds the process: an index, the handbook, the rules with their index and precedence, `decisions/`, a
  glossary, `reference/`, `plans/` and `released-plans/`.
- Work enters through `/spec` (a Story or a Bug) or, for a Task, at `/plan`. `/implement` refuses without the
  confirmations the path and issue type require, builds the change as increments in one pull request, has the draft
  reviewed in rounds by an independent `reviewer-agent`, then offers it for one approving review, from an automated
  reviewer or a person. A person merges. `/improve` changes the process.
- Commits and pull request titles follow `type(scope): description (BI-n)` with a `Refs:` footer. Pull requests are
  squash-merged with the title as the commit, and a required check fails a title that breaks the grammar (Q2).
- Every push to a pull request runs the tests, and fails when a changed line or branch of the proxy is not covered, or
  when the total falls below a recorded minimum that only goes up (Q4, Q10).
- The suite covers the retry, status, validation and ADOMD adapter paths it misses today (Q10).
- Nothing private is written here. A rule says what that covers. Text with a recognisable private shape is refused before
  a push leaves the machine, and again in CI. The rest is for the reviewer and the person (Q3).
- An agent works behind gates, all listed in `.sdd/rules/gates.md`: which block, which only warn, and which rest on a
  person. It never merges, approves, tags, releases or changes a setting (Q12).
- The handbook separates three moments:

  | Moment | What happens | Who |
  |---|---|---|
  | Merged | `master` changes. Nothing is built or deployed | A person merges |
  | Released | A `vX.Y.Z` tag runs the tests and publishes the source zip as a GitHub release, once | A person pushes the tag |
  | Deployed | The private Terraform pipeline is pointed at the new version and builds the function from that zip | A person, in the deploying repository |

- A plan moves to `released-plans/` in its own pull request, before the approving review. The folder means merged; the
  tag says which version carries the change (Q5).
- A ticket that changes what the zip holds is done once its version is deployed. One that changes only tests, CI or
  the process is done at the merge, and needs no tag.

What stays identical (Q1): the proxy's code and behaviour, what every existing test asserts, what a tag does, and the
list of files in the release zip. Rollback: revert the pull request, and switch the rollout's settings back.

### Scope

Covers `.sdd/`, `.claude/commands/`, `.claude/agents/`, `.claude/settings.json`, `CLAUDE.md`, new tests in the test
project, a CI workflow with the title check, the private-text check, the tests and the coverage gate, a push hook, the
style checks with `.editorconfig` and `ruff.toml`, `check_tests.py` for tests that would never run,
the exclusion of the process files in `release.yml` and `.gcloudignore`, a `.claude/worktrees/` line in `.gitignore`,
and `README.md`'s link to the process and its sentence on what the zip leaves out.

Leaves alone:

- `Function.cs`, `Xmla/`, both `.csproj` files and the `.sln`. A bug a new test exposes is reported, not fixed here.
- What each existing test asserts, and `release.yml`'s own test run, which measures no coverage.
- Every other repository.
- Text that was already public before this change.

### Trade-offs and risks

- **Everything written here is public.** Plans, decisions, commit messages and review comments can be read by anyone,
  and a deleted line stays in the history. The check knows shapes, not meaning: a customer's name, an incident's
  details, or a project ID that reads as ordinary words gets past it, and only a reader stops those (Q3).
- **The check can refuse harmless text.** It has no list of exceptions, since that would be a way around it. The text is
  changed to a placeholder, such as an `example.com` address.
- **The local blocks stop mistakes, not intent.** The deny list matches how a command is usually written, so another
  spelling gets past, and it loads only in a session started in this repository. The push hook can be skipped, and works
  only in a clone where it was switched on. What must hold is a GitHub setting or a required check.
- **Some actions are stopped only locally.** GitHub lets an account with write access merge an approved pull request and
  create a tag or a release, and an agent uses a person's account.
- **A change to a gate is announced, not blocked.** The reviewer and the pull request's description point it out (Q12).
- **Less detail in the plans.** Evidence from a private repository is cited without its details, so a reader without
  access cannot check it. The details stay in Jira.
- **A fix can be merged and never deployed.** Two manual steps follow the merge, one of them in another repository. The
  handbook names both, and the pull request says which apply.
- **A tag releases all of `master`.** Everything merged since the last tag ships with it, so a pull request merges only
  when what it carries may run in production.
- **Tests that describe today's behaviour can preserve a bug.** Each one that does says so in a comment, so the ticket
  that fixes it knows to change the test. A bug with a security consequence is reported in Jira alone: no test or
  text here describes it.
- **The gate can refuse a change to dead code.** Three branches and one line of `Function.cs` cannot run (Design). A
  change to one of those lines fails until it removes the dead code or makes it reachable, which is the intent.
- **The suite gets slower.** 17 seconds become about 26, most of it real retry waits.
- **The ADOMD stand-in imitates a server.** It proves how the adapter handles answers of those shapes, not that Power
  BI sends them.
- **A CI check blocks only when `master` requires it.** The checks are new, so the rollout makes them required and
  confirms every other setting. The local blocks work from the merge.

### Proof

- **Structure.** Each file the ticket names exists, and each choice listed under Decisions has its record, shown by a
  table in the pull request.
- **Nothing broken.** Every relative link and anchor in `.sdd/`, `.claude/`, `CLAUDE.md` and `README.md` resolves,
  checked by a script run once and quoted in the pull request, not committed.
- **Code unchanged.** `git diff --stat origin/master` lists no `.cs` file outside the test project, and no `.csproj` or
  `.sln`. `dotnet test -c Release` passes, the 26 tests of `7b61b10` among them.
- **The coverage is reached.** CI's own run reports the total, and the recorded minimum is that figure.
- **The gate refuses what it should.** Its script's tests cover a total at the minimum and just under it, a minimum
  lowered against `master`, and a line with half its branches taken. Before the pull request is opened, a scratch
  copy shows the whole gate failing on an uncovered changed line and on a half-taken branch, and passing on a covered
  one.
- **The zip's file list is unchanged.** `release.yml`'s `git archive` command, as it is on `master` run on `master`,
  and as it is on the branch run on the branch, print the same list of files.
- **The title check works.** Its tests pass this pull request's title, a Dependabot title and a title with `!`, and
  fail a title with no type, no key or two keys. The job is seen running on this pull request, once more after an edit.
- **The private-text check works.** Its tests refuse each shape, and pass the placeholders and public names this repository
  uses. The push hook is run against a throwaway local remote. It refuses a shape in a commit message, and one in a line
  that a later commit removes. In an agent's session it also refuses `master`, a tag, a deletion and a forced push. An
  ordinary push and a person's tag go through.
- **Each convention check refuses what it should.** In a scratch copy, a badly formatted C# line, an analyzer finding, a
  skipped C# test, a ruff finding, a skipped script test, a script with no test and a broken workflow each fail their
  check, which passes once the line is put back.
- **Each required check blocks.** After the rollout, a throwaway draft pull request with a wrong title, a made-up GUID in
  its description and an uncovered line shows `text` and `tests` red and its merge blocked, then both green once each is
  corrected. It is closed unmerged.
- **The tests run on a pull request.** The `tests` job is seen green on this one. No production line changes here, so
  its changed-line step has nothing to judge: the scratch runs above are its proof.
- **The commands work.** `/plan` ran on a real ticket, BI-804, on 2026-12-29. Its steps worked in order and it produced a
  plan, committed on that ticket's own branch. What the run found missing in the command is added here.
- **Nothing private is published.** The whole diff, the commit messages and the pull request's text are read against
  the rule before the first push, and again before the pull request is marked ready.

No live run: nothing here calls the deployed function or Power BI, and no tag is pushed.

Boundaries: the title check reads the pull request title, the private-text check reads Git's log, and the coverage
script reads coverlet's report, each covered by its tests above. The adapter reads an XMLA server's
answers, covered by the stand-in: rows, a fault, an error after the first row, an unrecognised answer, and a refused connection.

## Approach

### Projects touched

The process layer (`.sdd/`, `.claude/`, `CLAUDE.md`), the test project, `.github/`, `.gitignore`, `.gcloudignore` and
`README.md`.

### What the investigation established

| Fact | How it is known |
|---|---|
| A merge runs nothing. `release.yml`, on `push` of a `v*` tag, is the only workflow file | Read |
| The tests first run on the tag, after the merge. No pull request has run them | Read, and the Actions history |
| A tag runs `dotnet test -c Release`, zips the tagged tree and creates the GitHub release, which fails when one exists | Read |
| `v0.1.0` is the only release, and nothing on `master` is unreleased | `git rev-list --count v0.1.0..origin/master` prints 0 |
| The zip holds every tracked file but the tests, the solution and `.github/`, so process files would enter it | Run on a scratch copy, where excluding them restored today's list |
| Publishing a release deploys nothing: the deploying repository chooses the version, and holds the function's timeout and environment variables | Read in the deploying repository |
| The proxy's HTTP contract has a caller in another repository | Read in the calling repository |
| An approving review is dismissed by a later push | GitHub API |
| The repository is 791 lines of C# in four files, 645 lines of tests in eight, and four pull requests in sixteen months | Counted |
| 26 tests pass in 17 seconds, about 75 seconds with a first restore and build. They cover 303 of 348 lines and 92 of 106 branches, 87% of each | Run on a scratch copy of `7b61b10` |
| Uncovered lines: all 29 of the ADOMD adapter, 14 in `Function.cs`, 2 generated by the framework. The uncovered branches are all in `Function.cs`: three missing headers, a `null` body, impersonation, retry on an HTTP status or on message text, an unusual exception message, a response that cannot be written | coverlet's report |
| 345 of 348 lines and 103 of 106 branches are reachable, 448 of 454 together, 98.68%, with no production change | Prototype tests on the scratch copy, the same total in three runs |
| The real ADOMD client opens, queries and fails against a small HTTP server on the loopback address, so the adapter is testable offline, on every line | Run |
| diff-cover 9.7.1 judges only lines in a Cobertura report: a changed line with half its branches taken passed at 100%. It cannot read coverlet's LCOV report at all | Run |
| The private-text check finds nothing in any tracked file today, test data and README included | Run on every file but the `.sln`, with a 66-line prototype |
| A push hook sees the target however `git push` is spelled | Run against a local remote, with `git -C`, `git -c`, `+ref`, `--tags` and a deletion |
| Deny rules hold for a chained command, a leading variable and the PowerShell tool, and miss some other spellings | Run in Claude Code 2.1.283, and its documentation |
| Secret scanning and push protection are on: GitHub refuses a push that holds a known kind of credential | GitHub API |
| Actions cannot approve a pull request, and a workflow's token is read-only by default | GitHub API |
| A ticket's worktree under `.claude/worktrees/` does not break the main folder's build: .NET skips folders that start with a dot | Run, with a file that does not compile placed there |

### Design

The text is written as this repository's own process, in general terms.

| Target | What it holds |
|---|---|
| `.sdd/README.md` | The index. Audiences: developers read `CLAUDE.md`, the rules and XML comments; callers and operators read `README.md` |
| `.sdd/handbook.md` | Foundations, flow, proportion, authorisation, increments, deviations, the three moments above, a change coordinated across repositories, the approving review, how the ticket's status follows the stage, Definition of Done, improvement |
| `.sdd/rules/README.md` | The index and precedence. `public-text.md` outranks every other rule, then `gates.md` |
| `.sdd/rules/gates.md` | The one table of gates (below), linked from `CLAUDE.md`, the handbook and `/implement` |
| `.sdd/rules/public-text.md` | What is never written here, where it goes instead, and who checks (below) |
| `.sdd/rules/commit-convention.md` | The grammar, with `(BI-n)` and `Refs:`. Scopes: `proxy`, `xmla`, `release`, `ci`, `sdd`. Version impact below. The ticket branch and its worktree |
| `.sdd/rules/documentation.md` | Audiences and prose. Its stale-documentation checklist names `README.md`'s headers, body, status codes, log fields, retry variables and runtime contract |
| `.sdd/rules/project-structure.md` | The function at the root, `Xmla/` as the seam around ADOMD, the tests and their `TestInfrastructure/`, and why the root holds exactly one `.csproj` once zipped |
| `.sdd/rules/dotnet.md` | Build and test commands; the coverage gate and how to run it locally; tests go through `HandleAsync` with a fake connection, or drive the adapter against the loopback stand-in, never reflection or a live endpoint; both sides of each retry and status rule; a bug fix starts with a failing test; no secret, connection string or raw header in a log line, asserted by a test; how a release is cut |
| `.sdd/reference/testing-at-the-boundaries.md` | Why inputs written elsewhere need their own tests: ADOMD's exceptions and results, the caller's request, the retry variables |
| `.sdd/glossary.md` | XMLA, ADOMD, DAX, semantic model, impersonated user, transient failure, retry budget, phase, release zip, merged, released, deployed, live run, main folder, ticket worktree |
| `.claude/commands/` | `/spec`, `/plan`, `/implement` and `/improve` |
| `.claude/agents/` | `claim-checker`, `repo-explorer`, `reviewer-agent` and `test-writer`. The reviewer's brief names this proxy's risks: private text, a secret in a log line, a retry that outlives the request, a status code or field a caller reads changed without notice. It also calls out every change to a gate, a check script, the minimum or the settings file, as a warning |
| `.claude/settings.json` | `permissions.deny`, about 40 patterns for each of the Bash and PowerShell tools, and a session-start hook that switches the push hook on |
| `CLAUDE.md` | Short, delegating to `.sdd/rules/`, with the one command that switches the push hook on in a new clone |
| `.github/hooks/pre-push` | Runs the private-text check on what the push would publish, for everyone. In an agent's session it also refuses `master`, a tag, a deletion and a forced push. It refuses when Python is missing |
| `.github/scripts/check_private_text.py` and its test | The shapes, in Python's standard library. It names the place and the kind, never the text |
| `.github/scripts/check_pr_title.py` and its test | The title check, in Python's standard library. `.github/` is already outside the zip |
| `.github/workflows/ci.yml` | On `pull_request`, drafts included, with `contents: read` only. Job `text`, on an edit too: the title check, then the private-text check on the title, the description, the commit messages and the added lines. The title and the description are passed through the environment. Job `tests`, on every push: `dotnet test -c Release` with coverage, then the gate below |
| `.github/scripts/check_coverage.py` and its test, `.github/coverage-minimum` | The parts of the gate no tool gives, in Python's standard library, and the recorded minimum |
| `release.yml`, `.gcloudignore` | `.sdd/`, `.claude/` and `CLAUDE.md` added to what each leaves out |

**The public-text rule.** Never written in a file, a commit message, a pull request or a review comment here: a secret,
a project ID, an account, a hostname, a customer's name, an incident's details, how a private repository works beyond
what this repository's public files already say, or anything else that should be private. It goes in Jira, and the text
here says what a reader needs without it. A GitHub user name is public, and is not an account in this sense.

The check covers what has a shape: an e-mail or service account address, a GUID, a cloud provider's hostname, a cloud
project ID in its usual forms, and a password or secret given a value. It reads every added line and message of the
commits a push would publish, so a line removed by a later commit still counts. The patterns are generic and name
nothing of ours. The rule is checked at these points:

| Where | What is checked | On a finding |
|---|---|---|
| `/plan`, before the plan is pushed | The plan | Rewritten before any push |
| `/implement`, before each push, and before it opens or edits the pull request or posts a comment | The whole diff, the commit messages, the pull request's text and comments, read against the rule and passed through the check | Fixed before it is pushed or posted. When it is already in an unpushed commit, that commit is rewritten |
| The push hook | The shapes, in the commits and their messages | The push is refused |
| The `text` job | The shapes, there and in the title and description | Red. The text is already public, so it is treated as leaked |
| The `reviewer-agent`, each round | The same, as published | Blocking. The comment names the place and the kind, and never quotes the text |

A secret that was pushed is treated as leaked: it is rotated, not only deleted.

**The gates.** `gates.md` is this table, with what to do when each one fails. An agent never weakens, skips or works around
a gate: it stops and asks. The admin rollout, after the merge, sets or confirms every GitHub setting the table names.

| What could go wrong | What stops it | Where | Kind | Who may override |
|---|---|---|---|---|
| A change breaks the proxy | The suite | `tests` | Blocks | Nobody |
| A changed line or branch is untested, or the total falls | The coverage gate | `tests` | Blocks | Nobody |
| A merged commit does not name its ticket | The title check | `text` | Blocks | Nobody |
| Private text with a shape is published | The private-text check | Push hook, then `text` | Blocks | Nobody: the text changes |
| A known kind of credential is pushed | GitHub's push protection | Setting | Blocks | A person, on GitHub |
| Code merges unreviewed, or changes after its review | One approving review, never the author's, dismissed by a later push | Setting | Blocks | Nobody |
| `master` is changed without a pull request | Its protection, and the local block | Setting, push hook, deny list | Blocks | Nobody |
| A released version changes | Tags that cannot be moved or deleted, and immutable releases | Setting | Blocks | Nobody: a new version is tagged |
| An agent merges, approves, tags, releases, dispatches a workflow, changes a setting or runs `gcloud` | The local block | Deny list, and the push hook for tags | Blocks the usual spellings only | A person does it themselves |
| A gate is weakened | The reviewer calls it out, and the pull request's description lists it | Review | Warns | The person who merges |
| A name, an incident's detail or an unusual ID is published | Reading against the rule | Reviewer, then the person | Rests on a person | Nobody |
| A merge carries what may not run in production, or a wrong version is tagged | The person who merges or tags | Handbook | Rests on a person | That person |

**The tests added.** About 25, in the existing style, with priority to the retry and timeout paths:

- Retry and status: a retried and a refused HTTP status, a retry decided by message text, an invalid entry in the
  backoff variable, an exception with no message or a long one, a response that cannot be written.
- Contract: each missing header, a `null` body, a query run as an impersonated user.
- Adapter: a loopback server in `TestInfrastructure/` answers the real ADOMD client with fixed XMLA. Rows, a fault, an
  error after the first row, an unrecognised answer and a refused connection each reach their translated exception.
- One is known to pin a defect: after an unrecognised answer, closing the connection fails too, so the caller gets a
  `500` in place of the per-query error.

**The coverage gate.** The `tests` job runs four steps, and any of them fails it:

1. `dotnet test` with the `coverlet.collector` the test project already references, writing Cobertura.
2. `check_coverage.py` compares the total, lines and branches together, with `.github/coverage-minimum`, and refuses a
   minimum lower than `master`'s. The minimum is a whole percent, rounded down from what the suite reaches: 98. Exact
   decimals would fail a change that only deletes covered lines.
3. The same script writes a copy of the report in which a line with a branch not taken counts as not covered.
4. `diff-cover`, pinned, reads that copy against `master` with `--fail-under=100`. On the scratch copy this refused the
   half-taken branch it had passed before, and passed a covered line.

Only the proxy's own code is judged: coverlet leaves the test project out. There is no exclusion list, because nothing
needs one. The adapter is covered through the stand-in, so a later change there, such as a command timeout, is tested
the same way. What stays uncovered is six points, all counted in the total:

| Where | Why it cannot run |
|---|---|
| `Function.cs` 431, one branch, and line 468 | The retry loop always returns or throws before it runs out |
| `Function.cs` 585, one branch | No caller passes a null |
| `Function.cs` 617, one branch | The only caller never passes an empty list |
| Two lines of the generated entry point | They start the web server, and are not in git |

**A change coordinated across repositories.** Each repository has its own ticket, linked to the others, and its own
plan. Each plan names the shared contract, the order of deployment, and how its side works with the other's old
version, since the two are never deployed at the same instant. A limit that spans them, such as a retry budget inside
a timeout, is written down where the code that depends on it is. Another repository is read, never changed from here.

**Version impact.** The version is chosen by the person who tags, from the titles merged since the last tag. While the
version is below 1.0, a `feat` or a `!` moves the minor and anything else that changes the zip moves the patch. `!`
marks a change a caller or the deployer has to act on: a header, a body field, a status code, a log field, an
environment variable, the entry point or the runtime.

**Live run.** Anything that calls the deployed function or a Power BI endpoint, or pushes a release tag. It runs only as
a plan names it, with a person's yes.

**Proportion triggers.** Normal: it changes the HTTP contract, the retry policy, a timeout or a log field; it touches
how a credential is handled; it touches CI or the release; it needs a live run; a question was still open. High: the
approach was not obvious; material operational risk, such as a leaked secret, a request that never ends or a broken
caller; a coordinated change in another repository; open evidence to settle first.

**`/implement`'s checks.**

| The diff touches | Run |
|---|---|
| Any `.cs`, `.csproj` or the `.sln` | `dotnet test -c Release` with coverage, then the gate's steps as CI runs them |
| `release.yml`, `.gcloudignore`, or a new file or folder at the root | `release.yml`'s own `git archive` command, and its file list read |
| `.github/` | The three scripts' tests, and the workflow seen running on the pull request |
| A gate: `.github/`, `.claude/settings.json` or `gates.md` | The change listed under its own heading in the pull request's description |
| Markdown only | Every relative link and anchor in the changed files resolves |
| Anything | The public-text check above |

**Decisions recorded**, each with its choice and its reason:

- a merge deploys nothing, a tag releases, and another repository deploys
- a plan is filed by its own pull request (Q5)
- what is written here is public, so nothing private is written here (Q3)
- a pull request is tested on every push (Q4)
- a merge needs the review rounds and one approving review, from an automated reviewer or a person (Q2)
- a change across repositories has one ticket and one plan in each (Q6)
- an urgent change is a Story or a Bug taken first (Q9)
- the ticket's status follows the stage (Q9)
- a changed line is fully covered and the total never falls, with no exclusion list, and no duplicate or mutation gate
  (Q10)
- which gates block, which warn and which rest on a person (Q12)

**Rejected routes.**

- Linking to a process kept in a private repository instead of carrying one: a reader or an agent here would not have
  it.
- A release pull request that computes the version and files the plans: it changes how this repository releases, for
  one release so far.
- An existing secret scanner for private text: they look for credentials, and GitHub's already runs here. The rule also
  needs addresses, hostnames and project IDs, which is five patterns.
- The private-text check in CI alone: pushed text is already public.
- A required owner's approval for a change to a gate: a warning is enough (Q12).
- Leaving the ADOMD adapter untested, with a list of excluded lines: the loopback stand-in covers it, and the list would
  weaken the gate where the next change lands.
- A hand-written changed-line check: diff-cover does it, once the report counts branches.
- `.gitattributes` `export-ignore` to keep process files out of the zip: it would split the exclusions between two
  files, when `release.yml` already lists the others and says why.

### Increments

One pull request, `BI-813` into `master`, one commit per increment.

1. **The structure and the rules.** `.sdd/README.md`, the handbook, seven rule files, the reference and the glossary.
   About 1,330 lines. Enables every later increment.
2. **The commands, the agents and `CLAUDE.md`.** Four commands, four agents, the settings file, the `.gitignore` line and
   the README link. About 1,260 lines. Delivers: the flow can be run, and an agent is stopped at the usual mistakes.
3. **The decisions.** The index and ten records. About 440 lines. Delivers: each choice is found in one place.
4. **The tests.** The stand-in and about 25 tests. About 420 lines. Delivers: the retry, status and adapter paths are
   pinned before anyone changes them.
5. **The checks on a pull request.** The title, private-text and coverage scripts, their tests, the push hook, the
   minimum, and `ci.yml` with `text` and `tests`. About 540 lines. Delivers: a wrong title, private text, a failing test
   or an uncovered change is a red check, and private text is refused before the push. The hook is switched on before
   this branch's first push.
6. **The zip stays as it is.** `release.yml`, `.gcloudignore` and the README's sentence on what the zip leaves out.
   About 10 lines. This is the risky one, because it runs only on a tag: it is proven by the archive listing above.

### Deviations

Found while building. None changes behaviour or scope. The one on the deny list changes a gate.

- **The `text` job has its own workflow, `text.yml`.** It also runs when the title or the description is edited. In one
  file, `tests` would be skipped on an edit, and GitHub reports a skipped job as a success, over a failed run.
- **30 test cases, and about 36 seconds**, not 25 and 26: 56 cases in all. The total is the 98.68% the prototype reached.
- **The process text is about 3,400 lines**, not 3,000. The handbook and three of the commands came out longer.
- **The README's link to the process** is in the last increment, with its other edit.
- **The deny list was reworded after its trial.** It now names one GraphQL mutation, not all, because the reviewer resolves
  threads with another, and it leads some `gh` patterns with a wildcard.
- **The plan of the `/plan` trial is committed**, on its own ticket's branch. The Proof first said it would not be.

**Added to the scope on 2026-12-29, asked for by Rafael.** The gates open with the conventions, each checked by CI or by
the agent:

| What | Change |
|---|---|
| `gates.md` | Opens with a table of the five: commit messages, titles, merge method, code style and test conventions |
| `.editorconfig`, `ci.yml` | `dotnet format`, and the SDK's recommended analyzers with xunit's as errors, on a pinned SDK. Passed on the command line, so no project file changes and the deployed build is the same |
| `.github/scripts/ruff.toml`, `ci.yml` | ruff's lint and format rules for the scripts, pinned |
| `ci.yml` | actionlint on the workflows, pinned |
| `check_tests.py` and its test | A test project outside the solution, a script or a test where the runner does not look, another framework, a skip that ruff does not see |
| `/implement`, `reviewer-agent`, `test-writer` | Run the checks before a push, and read what no machine judges |
| `release.yml`, `.gcloudignore` | `.editorconfig` stays out of the zip |

The steps are in the `tests` job, so the rollout's required checks stay two. The manual trial of the deny list is dropped,
and the list stays as it is.

**How a security fix is delivered here.** Approved by Rafael, 2026-12-29: a normal pull request with neutral wording and its
tests, with the deploying repository's change prepared before the first push, so the merge, the release, the version
update and the deployment follow on the day the review ends. It was approved as "before the merge", and Rafael moved it to
the first push the same day, because the fix is public from then. The details stay in Jira until it is live. It keeps
the failing test and the coverage gate. The rule is in `public-text.md`, and `dotnet.md`, `/plan`, `/implement` and the agents link to it.

### Rollout

By a repository admin, never an agent, after the merge. Each setting is set or confirmed, then read back with a read-only `GET`. The
required checks can be added only once they have run on a pull request:

- Squash merging only, with `squash_merge_commit_title: PR_TITLE` and `squash_merge_commit_message: COMMIT_MESSAGES`.
- The protection of `master`: `text` and `tests` as required checks, one approving review that a later push dismisses, no
  forced push or deletion, and all of it for administrators too. There is no `CODEOWNERS` file (Q12).
- A ruleset on tags, `refs/tags/v*`, active, with the rules `update` and `deletion` and no bypass. Creation stays open,
  because a release starts from it.
- Immutable releases on, so a later release's zip and tag cannot be replaced.
- `delete_branch_on_merge: true`, so a branch cut again for the same ticket pushes as a new one.

No tag follows this pull request: it changes nothing the function runs.

### Documentation impact

- **Developers:** `CLAUDE.md` and `.sdd/`, all new, with every gate in `gates.md` and how to run the coverage gate in
  `dotnet.md`.
- **Callers and operators:** `README.md` gains a link to the process and the longer list of what the zip leaves out. The
  rest of it stays.
- **Reviewers:** the title convention, squash merging and the public-text rule.

### Discovery

None.

## Open questions

- [x] Q1: What must stay identical, how is it rolled back, and does an external clock apply? -> The proxy's code, what
  its existing tests assert, its release behaviour, and the zip's file list. Rollback is a
  revert and the merge settings switched back. No external clock. Engineering, proposed in planning, from the ticket and the evidence above.
- [x] Q2: Which commit convention, merge mode and approval? -> `type(scope): description (BI-n)` with a `Refs:` footer,
  squash merge with the title as the commit, and one approving review from an automated reviewer or a person. Rafael,
  2026-12-28.
- [x] Q3: This repository is public, so anyone can read its plans, decisions and review comments. What may they say, or
  should it become private? -> It stays public, and the process is written in general terms. A rule bans project IDs,
  accounts, hostnames, customer names, incident details, secrets and anything else that should be private, and is a
  gate at `/plan`, at `/implement` and in the reviewer's brief. Rafael, 2026-12-28. A check for the shapes that can be
  recognised blocks before a push, with CI behind it. An earlier version of this answer said "no scanner": that was the
  orchestrator's choice, not Rafael's, and is reversed. The patterns: Engineering, proposed in planning.
- [x] Q4: No test runs on a pull request today. Should this ticket add one, and when does it run? -> Yes, on every push
  to a pull request: the suite takes about a minute, so waiting for the approval would save nothing. Rafael,
  2026-12-28.
- [x] Q5: A merge here deploys nothing, so when does a plan move to `released-plans/`: in its own pull request, or in one
  opened before each tag? -> In its own pull request, which costs no extra review. The tag says which version carries
  it. Orchestrator's default, shown to Rafael, 2026-12-28, confirmed with Technical-readiness.
- [x] Q6: How is a change that spans repositories ticketed: one ticket per repository, or one ticket with a plan in
  each? -> One linked ticket and one plan per repository, so each ticket has one status and one plan. Rafael,
  2026-12-28.
- [x] Q7: May this ticket edit the release workflow so the process files stay out of the release zip? -> Yes, in
  `release.yml` and `.gcloudignore`, with the zip's file list shown unchanged by `git archive`. Orchestrator's default,
  shown to Rafael, 2026-12-28, confirmed with Technical-readiness.
- [x] Q8: How much process text should 791 lines of code carry, and is it worth it? -> About 3,000 lines: every stage,
  gate and confirmation, without sections that have no subject here. The value: the repository has no process files, no
  test on a pull request and no record of its choices, and its behaviour is about to change. Every session reads the
  rules in full, so length has a cost on each ticket. Worth it at that size. Orchestrator's default, shown to Rafael,
  2026-12-28, confirmed with Technical-readiness.
- [x] Q9: Is an urgent change its own issue type, are agents carried for unattended builds, and which statuses does the
  process move? -> No type of its own: it is a Story or a Bug taken first. No such agents, as nothing builds this
  repository unattended. The BI project's own statuses. Engineering, proposed in planning.
- [x] Q10: Does the process enforce coverage, and at what level? -> Yes: tests are added to close what is reasonable of
  the gap from 87%, every changed line and branch is covered, and the total never falls below a recorded minimum that
  only goes up. Rafael, 2026-12-28. How it is measured, the whole-percent minimum of 98 and having no exclusion list:
  Engineering, proposed in planning, from the runs above. No duplicate or mutation gate, and a `test-writer` agent, as
  there is a suite to extend: Engineering, proposed in planning.
- [x] Q11: What language are the title and coverage checks in? -> Python, standard library only: the runner
  has it, and a .NET one would need a third project in a repository whose release allows one. The private-text check is
  the same. Engineering, proposed in planning.
- [x] Q12: Agents build this repository, so which gates stop them from doing harm, and does a change to a gate need a
  named owner's approval? -> The gates are defined here and enforced, not only written down. The tests, the coverage, the
  title and the private-text check block. A change to a gate only warns, in the review and in the pull request's
  description, with no named owner. Rafael, 2026-12-28. The deny list, the push hook and the rollout's settings:
  Engineering, proposed in planning, from the runs above.

## Confirmations

- Technical-readiness: Rafael Duarte, 2026-12-28
- Technical-readiness, with the scope added on 2026-12-29: Rafael Duarte, 2026-12-29
