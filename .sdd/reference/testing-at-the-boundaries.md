# Testing at the boundaries

Why input written elsewhere needs its own tests, and the patterns that give them. This is a reference, not a rule: read it
when planning a change that reads something another party writes.

A test's input is written by the person who wrote the code, from the same understanding. If that understanding is wrong,
both are wrong in the same way, and the test proves that the code agrees with itself.

---

## The boundaries

For each input a change reads, ask **who writes it**. If the answer is not "this repository, in this commit", it is a
boundary.

| Boundary | Written by | Read by | Tested by |
|---|---|---|---|
| The request: headers and JSON body | The caller | `HandleAsync` | `HttpContractTests`, `QueryExecutionTests`, `LogTests` |
| XMLA answers and ADOMD's exceptions | Power BI, and the ADOMD client | `Xmla/AdomdXmlaConnection.cs` | `AdomdAdapterTests`, against the stand-in |
| The exceptions that decide a status | The ADOMD client, .NET, the network | `ClassifyTopLevelStatusCode` | `StatusClassificationTests`, `TimeLimitTests` |

---

## Test the shapes, not only our shape

| Drift | Example here |
|---|---|
| Something missing | A header, the body, a message on an exception |
| Something empty or null | A `null` body, an empty impersonated user, a query with no text |
| Something in the wrong form | A body that is not JSON |
| Something that arrives late, or never | An error after the first row, a query with no answer |
| Something not recognised | An XMLA answer of an unknown shape |

For each one, decide what should happen and assert it. "It did not throw" is not a decision.

## What the stand-in proves

It proves how the adapter handles answers of the shapes it sends. It does not prove that Power BI sends them. When a live
run or an incident shows a new shape, add it to the stand-in with invented values, as a test that fails without the fix,
and then ask which other boundary has the same blind spot.

---

## See Also

- [.NET](../rules/dotnet.md#tests) for the rule this explains
