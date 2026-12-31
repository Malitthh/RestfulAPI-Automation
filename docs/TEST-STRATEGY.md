# Test strategy

What we test, why, and what we leave out.

## Who depends on it

[restful-api.dev](https://restful-api.dev) stores objects: a name, and any data you like. Think of a shop that keeps its products there.

- **The shop** saves a product and expects the same product back.
- **The shop's app** reads the answers. It breaks when a field disappears or a number becomes text.
- **The app's users** are there when the server has a bad day. They should see a short delay or a clear message, not a frozen screen and not two orders.

So we test two things: the API, and our own client in front of it (`Api/`).

## Risks

| Risk | What could go wrong | How bad | Tests |
| --- | --- | --- | --- |
| R1 | An object is lost, or comes back different | High | TC02, TC03, TC04, TC06, TC12 |
| R2 | A small change removes other data | High | TC05, TC11 |
| R3 | Wrong requests are accepted, or change something by accident | High | TC07 to TC10, TC13, TC14 |
| R4 | An answer changes shape and breaks the app | Medium | TC01, TC15, TC16 |
| R5 | A short outage, or a server that hangs, stops the app | High | TC17 to TC20 |
| R6 | A repeated request saves the same thing twice | High | TC21, TC22 |

Every test carries its risk as a label: `dotnet test --filter "Risk=R5"`.
`RepoRulesTests` fails if a test has no risk or a risk has no test.

## Local copy and real API

The real API allows 50 requests a day. One run needs about 37, so everyday runs use `LocalApi/LocalApiServer.cs`.

| | Local copy | Real API |
| --- | --- | --- |
| When | Every change | Once a day at most, by hand |
| What it proves | Our client and our tests work | The real API still behaves like the copy |
| Can break on request | Yes, so R5 and R6 can be tested | No |

A copy can be wrong. If only the live run fails, the API has changed: fix the copy, then the tests.

## Techniques, each with one example

| Technique | Plain meaning | Example here |
| --- | --- | --- |
| Equivalence classes | One value from each group that behaves the same | Every kind of JSON value in TC12 |
| Boundary values | Test at the edge | As many faults as we retry (TC17), then more (TC18) |
| Fault injection | Break something on purpose | `FailNext`, `NeverAnswerNext` |
| Idempotence | Doing it twice gives the same as once | PUT may repeat (TC22), POST may not (TC21) |
| Contract check | Exactly the agreed fields and types | `ApiResponse.As<T>()` |
| Test the check | Show that a check can fail | TC16 feeds four wrong answers to the contract check |

## Known issues in the API

Each has a test that says what *should* happen. The test passes while the fault is there, and fails when it is fixed. See `Support/KnownIssue.cs`.

| Id | What we did | What happened | What should happen |
| --- | --- | --- | --- |
| OBJ-1 | PATCH with only a new price inside `data` | 200, and all the other values in `data` are gone | The other values stay |
| OBJ-2 | POST without a name | 200, saved with the name `null` | 400, not saved |

OBJ-1 can be argued: some APIs only merge the top level. It is on the list because the data disappears without a warning, and the website does not mention it. In a real team you would ask the product owner.

## What we do not test, and why

- **Load.** The API is a free shared server.
- **Login.** This API has none. See [RestSharp-Automation](https://github.com/Malitthh/RestSharp-Automation) for that.
- **Speed.** Against a local copy the number would mean nothing, and one live call is not enough to judge.

## When is it good enough?

- All tests pass, and every known issue has a row above.
- `dotnet format` reports nothing.
- A failure is explained before anyone runs the tests again. Running until it is green hides bugs.
