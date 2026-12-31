# Code guide

How we write code here, and why. Each idea points to a place where you can see it.

## The principles

| Principle | In plain words | Where to look |
| --- | --- | --- |
| Single responsibility | One class has one reason to change | `RestfulApiClient` sends, `RetryHandler` retries, tests judge |
| Open for extension | Add a behaviour without editing what works | `RetryHandler` was added around the client; no endpoint method changed |
| Don't repeat yourself | A fact lives in one place | The number of retries is `RestfulApiClient.Retries`; the tests read it from there |
| Dependency injection | A class is given what it needs | The client gets its address and timeout, so a test can give it a local server |
| Immutable data | Data does not change after it is made | The models are `record`s; change one with `with { ... }` |
| Independent tests | Any test can run alone, in any order | Each test makes its own object with a unique name |
| Arrange, act, assert | Prepare, do one thing, check | The blank lines inside every test |
| Fail fast | Stop early with a clear message | A wrong `API_TARGET` stops the run and lists the right values |

## Weak and better

The weak examples are from the first version of this repo.

### 1. Never swallow an error

```csharp
// weak: a broken answer becomes "nothing", and the test looks in the wrong place
catch { return default; }
```

```csharp
// better: says what was expected and shows what came
throw new JsonException($"The body is not a {typeof(T).Name}. {error.Message} Body: {Body}", error);
```

### 2. Compare all of it

```csharp
// weak: checks three of the seven values
Assert.Equal("Apple", RequireString(fetched.Data, "brand"));
Assert.Equal("iPad Air", RequireString(fetched.Data, "model"));
Assert.Equal("256 GB", RequireString(fetched.Data, "capacity"));
```

```csharp
// better: finds a lost price too
AssertSame(request, response.As<ApiObject>());
```

### 3. Say exactly what is right

```csharp
// weak: a crash of the server (500) also passes
Assert.NotEqual(HttpStatusCode.OK, status);
```

```csharp
// better
Assert.Equal(HttpStatusCode.NotFound, response.Status);
```

### 4. Clean up in one place

```csharp
// weak: the same block at the end of every test
finally
{
    var (delStatus, _) = await _api.DeleteAsync(id);
    AssertDeleteAcceptable(delStatus);
}
```

```csharp
// better: the fixture remembers what was created and deletes it, also when a test fails
var created = await fixture.CreateObjectAsync(request);
```

### 5. One test, one question

The first version had a test that created, read, changed and deleted in one go, next to four tests that did the same steps. When create broke, five tests failed for one reason. Now each step has one test, and the name of the failed test tells you what is broken.

## Comments

- At most **2 lines**, or **5** above a class or record.
- At most **120 characters** in any line, code too.
- Write **why**: a limit, a trap, an odd answer. The code already says what it does.
- No history, no `TODO`, no switched-off code. Git remembers the old version.

```csharp
// weak: says what the next line already says
//cleanup

// better: you could not know this from the code
// Only methods that are safe to repeat are repeated: a second POST could create a second object.
```

## What checks these rules

| Rule | Checked by |
| --- | --- |
| Comment length, line length, leftovers | `RepoRulesTests`, using `Support/CodeRules.cs` |
| Every test has a risk, every risk has a test | `RepoRulesTests` |
| Layout and style | `dotnet format`, using `.editorconfig` |
| No compiler warnings | `TreatWarningsAsErrors` in the project file |

All of them run on GitHub for every pull request. A rule that only lives in a document is soon forgotten.
