# BI-804: Stop hanging Power BI queries and log what failed

> [!NOTE]
> **Historical record once released**
>
> Not a source of truth for current behaviour.

Path: high
Because: it needs a coordinated change in another repository (the caller takes over the retries, linked ticket), it
carries a request that never ends, and real alternatives were weighed for what stops one.

Ticket: BI-804 (Bug, no parent epic, read from Jira on 2026-12-29). This repository was read at `192e385`, whose
`Function.cs` and `Xmla/` are those of `v0.1.0`.

## Agreement

### Behaviour

- **The proxy waits for Power BI for at most 50 seconds in a request.** That covers the whole conversation: opening the
  connection, every query, and reading the answers. What is still hanging then is given up, and the answer is a `504`,
  the status a timeout already has.
- **The proxy does not wait a hang out.** A hang can outlast any single request; evidence in Jira. The proxy gives up
  on time, answers, and logs which semantic model was stuck.
- **The proxy tries once.** Retrying is the caller's, and the same query may come again for as long as a hang
  lasts. The two retry variables are no longer read.
- **A connection that breaks in the middle of a query is a `502`.** Today it is a `400` with `AdomdException` in
  `results`. The body is the one every `5xx` already has. A query that Power BI refuses stays a `400` with its error in
  `results`.
- **A request that was given up on does not disturb the next one**, on the same instance or elsewhere.
- **Every log line of a valid request says which query it is about**: the workspace, the semantic model and a code for
  the impersonated user. The line of a step adds the query's number, where there is one, and the time the step took. A
  failure adds the step it happened in and Power BI's message.
- **No address is logged.** An e-mail address in any logged text is replaced by `[email]`, and the impersonated user
  appears only as a code of 12 characters that cannot be turned back without the client secret.

The request, the shape of a successful answer, the shapes of the error bodies and the `x-request-id` header stay as
they are.

### Scope

Covers the time limit, the removal of the retries, the status of a connection that fails during a query, the log
fields, and the documents these make stale.

Leaves alone:

- Why Power BI does not answer. The logs this adds are what that needs.
- The caller's retries and time limits: the linked ticket.
- What the response body says, an address in Power BI's message included. Only the log changes.
- The `500` that an answer of an unknown shape can give when another query follows it, when it is empty and has no
  content type, or when it ends right after `</root>`. To the last query of a request, the others are a `400`
  ([Q9](#open-questions)).
- Making sure a query given up on stops on Power BI's side. The proxy asks for it and drops the connection. Whether
  Power BI obeys during a hang cannot be tested offline.

### Trade-offs and risks

- **A query that needs more than 50 seconds fails, every time.** Until today it had whatever the deployment's own limit
  left it. The known queries are quick; evidence in Jira.
- **The caller sees another status for one failure.** A connection that breaks during a query moves from `400` to
  `502`, and a caller that reads `results` on every `400` no longer finds that case there. The only known caller is our
  own function, and its own ticket covers this.
- **A failure that no retry can fix is a `502` too**, such as a refused sign-in during a query. The caller then repeats
  it for nothing. The type of the exception does not tell it from one that passes ([the statuses](#design)).
- **A failure that would pass on a second try is now the caller's to retry.** So the caller's change goes
  first.
- **A throttled query may come back as a rejected one.** If Power BI reports throttling as an error of the model, the
  answer is a `400`, which says not to retry. Today the proxy retries it when the message says so. Whether Power BI does
  that is not known. The new logs show it.
- **Repeated tries can leave work behind.** Each one given up on during a query is freed at once in the proxy. One
  given up on during workspace lookup or sign-in keeps a thread and a connection until the client gives up by itself.
  With a new try every minute that levels off, at 3 for a lookup and 6 for sign-in, and the next request is still
  answered ([the measures](#what-is-left-behind)).
- **Power BI may be running several copies of the same query.** Each try is a new query. Each carries a time limit that
  tells Power BI to stop it, so a copy should end by itself within about a minute. If Power BI ignores that limit
  during a hang, there is one more copy for each try until the hang ends.
- **Someone who has the client secret can test a guess of the account behind a code.** Nobody else can
  ([Q3](#open-questions)).
- **Alerts or saved log searches on the phase `retry` or the fields `attempt` and `maxAttempts` find nothing any
  more.**

### Proof

Unit tests, offline. The proxy's own limit is shortened in the tests through the internal constructor.

| Outcome | Shown by |
|---|---|
| A hanging connection is stopped | The stand-in accepts and never answers: `504` within the limit. Fails without the fix |
| A hanging query is stopped | The stand-in opens the session and never answers the query: the same |
| An answer that stops halfway is stopped | The stand-in sends one row and no more: the same |
| Several queries share one limit | A fake whose queries each take less than the limit and together more: `504` |
| A hang leaves nothing behind where the client can be stopped | In the three stand-in tests, the server sees its connection dropped |
| The next request is not disturbed | After three requests given up on, with their calls still blocked in the fake, the next one answers `200` with its own rows |
| Power BI is told the limit | The stand-in finds the time limit in the query it receives, 5 seconds above the proxy's |
| Cleaning up never fails a request | A fake whose disposal throws, and one whose disposal blocks: `504` within the limit |
| A caller that leaves is noticed at once | A fake that blocks and a request that is aborted: `499` before the limit |
| The proxy tries once | A timeout, a reset and a throttling message, while opening and while querying: one attempt each |
| A connection that breaks is a `502` | Through the real client and the stand-in: reset before the answer, cut after the first row, and a `503` in place of the answer. Each fails on today's code, which gives a `400` |
| A query Power BI refuses stays a `400` | Through the real client and the stand-in: refused at once, and refused after the first row. The body is the same as today |
| What is logged | Success, rejection, hang and invalid request: the exact fields of each line |
| No address is logged | An address in Power BI's message, in the workspace, in the model's name, URL-encoded, in markup, and across the point where a long message is cut |
| The body is unchanged | The same address is still in the response, and today's body assertions pass unedited |
| The account's code | Same user, any letter case: same code. Another user or another secret: another code. No user: no field |

Boundaries: Power BI's messages and the ADOMD client's exceptions, against the stand-in. The request's headers, in the
log fields: a workspace with escaped spaces, an endpoint with no path, an empty name, a very long one.

No live run is needed before the release. After the deployment, a person reads the log of the next requests: each one
has its workspace, model and times, and no line holds an address.

## Approach

### What stops a hang

Measured on 2026-12-29 on .NET 8 on Linux with the ADOMD client this project uses (19.84.1), against local servers in a
container with no network. A limit of 3 seconds was set, or the action was taken from another thread after 3 seconds.
The `powerbi://` route was tested too, with a local server answering for the names the client calls. Its answers were
made up until the client accepted them and ran a query, so it shows what the client does, not what Power BI sends.

| Tried | No answer to an XMLA request | Answer stops halfway | No answer to sign-in or lookup |
|---|---|---|---|
| Nothing | Blocked | Blocked | Blocked. The client gives up by itself after 200 s on each address |
| `Connect Timeout` in the connection string | Blocked | Blocked | Blocked |
| `Timeout` in the connection string | **Ends at 3 s**, connection dropped | Blocked | Blocked |
| `CommandTimeout` on the command | Blocked | Blocked | Does not apply |
| `Cancel()` | Ends only if the server acts on it. If the server ignores it, blocked. If the server does not answer it either, `Cancel()` blocks too | Blocked | Does not apply |
| `Close()` or `Dispose()` | `http://`: blocked. `powerbi://`: ends, connection dropped, and `Dispose()` itself throws | **Ends**, connection dropped | Blocked |
| Give up waiting | **The request is answered on time** | **The same** | **The same** |

`CommandTimeout`, `Cancel()` and `Close()` were run on the `http://` route only, `Dispose()` on both.

So no setting of the client is enough. Giving up on the wait is the one thing that always answers, and `Dispose()` and
`Timeout` clean up behind it.

### What is left behind

A prototype of the design ran on the `powerbi://` route with the real 50 seconds, in a small container with a small
share of one processor. The same query was sent every 60 seconds, 9 times in a row, and never answered. After each
`504` the container was frozen for 10 seconds, to stand for a platform that gives no processor between requests. A
healthy request for another semantic model followed at once.

| What never answers | `504`, slowest of the tries | Calls still blocked, try by try | The next healthy request |
|---|---|---|---|
| The query | 50.0 s | 0 | `200` in 9 to 558 ms |
| The answer, after one row | 50.0 s | 0 | `200` in 10 to 590 ms |
| The workspace lookup | 50.0 s | 1, 2, then 3 to the end | `200` in 10 to 559 ms |
| Sign-in | 50.1 s | 1, 2, 3, 4, 5, then 6 to the end | `200` in 665 ms, with 6 blocked (asked once, at the end) |
| The query, clean-up held back until after the freeze | 50.0 s | 0 | `200` in 10 to 523 ms |
| The answer, clean-up held back the same way (5 tries) | 50.0 s | 0 | `200` in 7 to 537 ms |

- **In the proxy.** `Dispose()` ends a stuck query, or an answer that stopped halfway, at once: the thread ends and the
  connection is closed. Nothing reaches a call stuck in lookup or sign-in. The client gives up on it by itself, after
  100 seconds for each of two tries on an address, and sign-in asks two addresses. So the blocked calls stop growing at
  3 and at 6. They ended when the server at last answered. Memory rose from about 100 to at most 138 MB in every run,
  as much where nothing stayed blocked.
- **The next request on the same instance** always got its own answer, never slower than the first request of a new
  instance (2.2 s). Neither the blocked calls nor their connections held it up. A query sent to the same semantic model
  once the hang was over worked too.
- **When the clean-up runs late.** With no processor after the answer, the clean-up may only run when the next request
  arrives. Held back until then, it freed the same, and that request was as quick and as right. **Nothing the caller
  gets depends on the clean-up**: the answer does not wait for it. What depends on it is when the thread and the
  connection are freed, and when Power BI sees the connection drop.
- **At Power BI.** The client sends its `Timeout` inside the query, and [the
  protocol](https://learn.microsoft.com/en-us/analysis-services/xmla/xml-elements-properties/propertylist-element-supported-xmla-properties)
  defines it as the time after which the server gives up and returns an error. It does not depend on the proxy still
  running. The dropped connection is the second signal. Neither was tried on Power BI itself. `Cancel()` would be a
  third, and is left out: it opens one more request to a service that is not answering, and can block as well.

### Files touched

| File | Change |
|---|---|
| `Function.cs` | The limit, the retries out, the log fields, the code of the account and the removal of addresses. About 170 lines out and 130 in |
| `Xmla/AdomdXmlaConnection.cs`, `Xmla/XmlaException.cs` | `Timeout` on the connection, and an exception of our own for a failed connection |
| `RetryTests.cs` | Replaced by `TimeLimitTests.cs`. The cases about one attempt and the status move there |
| `DiagnosticsTests.cs`, `QueryExecutionTests.cs`, `AdomdAdapterTests.cs`, `StatusClassificationTests.cs` | The rest of the proof |
| `TestInfrastructure/` | The stand-in can hang at each point. The fake can block. `TestEnvironment.cs` goes: it only sets the retry variables |
| `README.md` and the documents under [Documentation impact](#documentation-impact) | What they say about retries, limits and logs |

The zip holds the same files. No gate changes. The recorded coverage minimum goes up if the total does.

### Design

**One limit for the whole conversation with Power BI.** Today each step is called directly, and the request waits for
it. The open, the queries, the reading and the close move into one method that runs on its own thread, and the request
waits for that thread for at most 50 seconds, or until the caller leaves. That thread owns the connection and disposes
of it. When the wait ends first:

1. The request throws a `TimeoutException`, which already maps to `504`, or the cancellation that already maps to
   `499`.
2. `Dispose()` is started on another thread, not waited for, and its failure is ignored. On the `powerbi://` route it
   threw when it ended an unanswered request, and an exception nobody catches there would end the process.
3. The failure of the abandoned thread is observed and ignored.

A dedicated thread (`TaskCreationOptions.LongRunning`) rather than one of the pool: a blocked pool thread would delay
the timer that has to answer.

**The client's `Timeout` is 55 seconds, 5 above the limit.** It is there for Power BI, and in case `Dispose()` fails.
The runs above used 50 and 53, not 55. With 50 in both, Power BI's own timeout could arrive first, as the error of a
refused query: a `400`, which says not to retry.

**The numbers, as constants with their reasons beside them:**

| | Seconds |
|---|---|
| The platform's default limit for a request | 60 |
| Left for starting, reading the request and answering | 10 |
| The limit on the conversation with Power BI | 50 |
| The limit sent to Power BI with each query | 55 |

[The platform's default](https://docs.cloud.google.com/sdk/gcloud/reference/functions/deploy) is what a new function
deployed as the README shows gets, so the README says a deployment must not go under it. The limits of the deployment
and of the caller are in Jira. The 10 seconds are a judgement: a cold start was not measured, and Google's pages do not
say whether it counts.

**The slowest request.** Before: 4 attempts and 45 seconds of waits for each step, so the platform's limit always came
first. After: 50 seconds, plus the time to start and to answer. `502` and `504` tell a caller that it can send the
request again, `400` and `500` that it should not.

**The statuses:**

| What happens | Today | After |
|---|---|---|
| Anything hangs | The platform's own `504`, with no body of ours | `504`, with our body and `x-request-id` |
| The connection fails while opening | `502` after the retries | `502` at once |
| The connection fails during a query | `400`, `AdomdException` in `results`, after the retries | `502` at once, with the body of a `5xx` |
| The model rejects the query | `400`, `ModelQueryExecutionError` in `results` | The same |
| The answer to the last query has an unknown shape | `400`, or `500` when the close then fails | `400` with its error in `results`, or `502` where the client reports it as a failed connection |
| An answer of an unknown shape has another query after it, is empty with no content type, or ends right after `</root>` | `400` or `500` | The same |

**How a broken connection is told from a refused query.** By the type of the client's exception, as [the
rule](../rules/dotnet.md#code) asks, while the query runs and while its answer is read:

| During a query | The client throws | Status |
|---|---|---|
| Connection reset, or cut after the first row | `AdomdConnectionException` | `502` |
| HTTP `401`, `429` or `503` in place of an answer | `AdomdConnectionException` | `502` |
| Power BI refuses the query, at once or after the first row | `AdomdErrorResponseException` | `400` |

The adapter turns the first into an exception of our own, `XmlaConnectionException`. The function no longer puts that
one in `results`: it lets it through to the code that already answers `502` for a connection that fails while opening.
Both routes gave these types. **A failure that may pass and one that will not have the same type**: on the `powerbi://`
route only the message tells the `401`, the `429` and the `503` apart, and the rule keeps messages out of a status.

**The log.** A small private class holds what every line of a request repeats: the request's id and, once the request
is valid, `workspace`, `dataset` and `accountCode`. It replaces the id passed to each of today's calls.

| Field | Value |
|---|---|
| `workspace` | The last part of the endpoint's path, unescaped. Never the whole endpoint |
| `dataset` | The `x-pbi-dataset-name` header |
| `accountCode` | The first 12 hexadecimal digits of an HMAC-SHA256 of the address in lower case, keyed with the request's client secret. Absent without an impersonated user |
| `queryNumber` | From 1, on the lines about a query |
| `durationMs` | On the lines that end a step, and on the last line of the request for all of it |

- **The code is keyed because a plain hash can be guessed.** Anyone can hash a list of addresses and compare, and
  shortening does not help: with a few thousand addresses, 12 digits still name one. The request already carries a long
  random secret, so no new setting is needed. The code is the same from one day to the next, until the secret changes.
- **Addresses are removed in the one method that writes a line**, from every text field, so a new call cannot forget
  it. Anything with an `@`, or its URL-encoded form, between two delimiters is replaced, which takes the application's
  own sign-in name too. The impersonated user is also replaced literally. The expression runs without backtracking,
  because the text is not ours.
- **It runs before the message is cut**, so a cut cannot leave half an address. The cut moves from 220 to 1,000
  characters: Power BI puts the identifier its support asks for at the end of the message.

**What the change removes:** the retry loop, its settings and variables, its lists of statuses and words, the phase
`retry`, `attempt` and `maxAttempts`, and a branch of the code that could not run.

**Routes rejected:**

- **`CommandTimeout`, `Connect Timeout` or `Cancel()`**: the table above.
- **`Timeout` alone**: it misses an answer that stops halfway, sign-in and lookup, and counts for each HTTP request, so
  an open made of several could pass the limit.
- **A limit for each step**: more numbers, and their sum is what has to fit.
- **One process for each request, killed at the limit**: leaves nothing behind, and costs a start of the runtime each
  time.
- **Restart the instance after a hang**: frees everything, and drops a request being served beside it.
- **Our own XMLA client over an HTTP client that can be cancelled**: a new client to maintain, for the few minutes of a
  blocked thread.
- **A key for the code in its own setting**: independent of the client secret, and needs a new secret deployed.
- **A random key for each instance**: the same account would have another code each day.

### Increments

1. **The proxy tries once** (about 160 lines out, tests rewritten). Enables the next one: a single call to put a limit
   on.
2. **A hang is a `504` within the limit** (about 60 lines, 150 of tests). Starts with the three failing stand-in tests.
   The risky one: look at the threads and at the clean-up.
3. **A connection that breaks during a query is a `502`** (about 15 lines, 60 of tests). Starts with the failing tests.
4. **The log says which query failed, and no address** (about 70 lines, 120 of tests).

Each one updates the documents it makes stale. They merge together, in one pull request.

### Release and deployment

- **Title:** `fix(proxy)!: stop a hanging query and log what failed (BI-804)`. The `!` is for the status of a broken
  connection, the retry variables and the log fields.
- **The release notes say**, for whoever calls or deploys the proxy: a connection that breaks during a query is now a
  `502` and no longer a `400` with `AdomdException` in `results`. An answer of an unknown shape is now a `400`
  with its error in `results` when it answers the last query of a request, where some gave a `500`. It can still be a
  `500` when another query follows it, when it is empty and has no content type, or when it ends right after `</root>`. A
  hang is a `504` after 50 seconds. The proxy does not retry, and does not read `PBI_XMLA_RETRY_MAX_ATTEMPTS` and
  `PBI_XMLA_RETRY_BACKOFF_SECONDS`. The log has no phase `retry`.
- **A tag has to follow.** The minor moves: `v0.2.0` when nothing else was released since `v0.1.0`.
- **The deploying repository changes the version only.** Read there: nothing depends on what this removes.
- **Order: the caller's change first, then this one.**

| Deployed | What happens |
|---|---|
| The caller's new version, this proxy's old one | Works. A hang is the platform's `504`. A quick failure may be retried on both sides |
| The caller's old version, this proxy's new one | To avoid: the proxy no longer retries, and the caller's change is not there to do it |

**What the caller can rely on:** `504` for a hang, 50 seconds after the request starts to run, `502` for a broken
connection, and `400` only for what a retry cannot fix, throttling reported as a refused query aside. Its own limit for
a call has to be above the platform's.

**Going back:** the deploying repository points at the version before. The caller can stay as it is.

### Who calls the proxy

The only known caller is our own function; evidence in Jira.

### Documentation impact

- **Caller:** `README.md`: the statuses `502` and `504`, the 50 seconds, and that the proxy does not retry.
- **Operator:** `README.md`: the log fields and phases, how to find an account by its code, the retry section and its
  two variables out, and that a deployment's own limit must not go under the platform's default.
- **Developer:**
  - [.NET](../rules/dotnet.md): the example with `RetryTests`, the time the suite takes, the two rules about retries,
    the example test name, and the count of lines that cannot run.
  - [The handbook](../handbook.md): the example that says the proxy retries a timeout.
  - [Glossary](../glossary.md): "Transient failure" and "Retry budget" go, and one term for the limit comes in.
  - [Testing at the boundaries](../reference/testing-at-the-boundaries.md): the two rows about retries.
  - [Project structure](../rules/project-structure.md), [Commit convention](../rules/commit-convention.md),
    [Documentation](../rules/documentation.md) and [the SDD index](../README.md): the words "retries" and "retry
    variables".
  - The comments beside the constant, the clean-up and the code.

No decision record: each choice protects one place, and is explained there.

### Discovery

None. What stays unknown about Power BI itself needs these logs first, and nothing here depends on it.

## Open questions

- [x] Q1: When the connection to Power BI breaks in the middle of a query, should the proxy answer `502`, so that the
  caller retries it, or keep the `400` with `AdomdException` in `results`? -> `502`. Rafael Duarte, 2026-12-29.
- [x] Q2: How long should the proxy wait for Power BI? -> 50 seconds for the whole conversation, below the platform's
  default of 60. Rafael Duarte, 2026-12-29, as part of the decision on the caller's retries.
- [x] Q3: What is logged in place of the account? -> An HMAC-SHA256 of the address, keyed with the client secret the
  request carries, its first 12 hexadecimal characters. Chosen while planning, with the reasons under
  [Design](#design). Confirmed with the plan, Rafael Duarte, 2026-12-29.
- [x] Q4: Does anything else call the proxy? -> The only known caller is our own function; evidence in Jira.
- [x] Q5: Who retries? -> Only the caller. Rafael Duarte, 2026-12-29.
- [x] Q6: What stops a hang? -> Giving up on the wait, with `Dispose()` and `Timeout` behind it. By experiment, above.
- [x] Q7: Does the deployment need another limit? -> No. By Q2.
- [x] Q8: Can repeated tries during a hang pile up, or disturb the next request? -> In the proxy they level off, at 6
  blocked calls at worst, and the next request is still answered. By experiment, [above](#what-is-left-behind). At
  Power BI it depends on whether the time limit sent with the query is obeyed, which only the logs of a real hang can
  show.
- [x] Q9: When closing the connection fails after an answer of an unknown shape to the last query, should the caller get
  that query's error as a `400`, as for other answers that cannot be read, or keep the `500`? -> The `400`. Rafael
  Duarte, 2026-12-29, asked during the review of the pull request.

## Confirmations

- Product-alignment: Rafael Duarte, 2026-12-29
- Technical-readiness: Rafael Duarte, 2026-12-29
