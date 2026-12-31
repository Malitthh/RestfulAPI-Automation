# RestfulAPI-Automation

API tests in C# with .NET's own `HttpClient` and [xUnit](https://xunit.net).

The API is [restful-api.dev](https://restful-api.dev), a free one made for practising. It stores objects, like the products of a small shop. These tests ask two questions:

1. **Can we trust the API?** Is a product saved, changed and deleted exactly as asked?
2. **Can we trust our own code when the API has a bad day?** What happens when it is down, slow or silent?

Many test projects only ask the first one. The second is where real apps lose orders or send them twice.

For an API with a login, see [RestSharp-Automation](https://github.com/Malitthh/RestSharp-Automation).

## What you need

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check it with `dotnet --version`; it should start with `10.`
- [Git](https://git-scm.com/downloads)
- An editor, for example [Visual Studio Code](https://code.visualstudio.com) with the C# Dev Kit extension

No account or API key is needed.

## Quick start

```bash
git clone https://github.com/Malitthh/RestfulAPI-Automation.git
cd RestfulAPI-Automation
dotnet test
```

You should see **37 tests pass**. Two of them watch real faults in the API; [the strategy](docs/TEST-STRATEGY.md#known-issues-in-the-api) explains how.

For a report you can open in a browser:

```bash
dotnet test --logger "html;LogFileName=report.html"
```

Open `TestResults/report.html`.

## Use the API by hand first

You cannot test what you do not know. These commands work in Git Bash, macOS and Linux.

1. See what is there: `curl https://api.restful-api.dev/objects/7`
2. Save a product, and note the `id` in the answer:

   ```bash
   curl https://api.restful-api.dev/objects -H "Content-Type: application/json" -d '{"name":"Practice phone","data":{"color":"Blue","price":199.5}}'
   ```

3. Lower only the price:

   ```bash
   curl -X PATCH https://api.restful-api.dev/objects/ID -H "Content-Type: application/json" -d '{"data":{"price":150}}'
   ```

4. Read it back: `curl https://api.restful-api.dev/objects/ID`. Where is the colour?
5. Delete it: `curl -X DELETE https://api.restful-api.dev/objects/ID`

Step 4 is a real finding. A shop that lowers a price would lose the rest of the product. TC11 watches it.

## Local copy or real API

The real API allows 50 requests a day, and one run needs about 37. So the tests start a small local copy of it, and you can run them as often as you like, even offline. The copy can also break on request, which the real one cannot.

Once a day, run them against the real API to see if the copy is still right:

```powershell
# Windows PowerShell
$env:API_TARGET = "live"
dotnet test
Remove-Item Env:API_TARGET
```

```bash
# macOS / Linux
API_TARGET=live dotnet test
```

## How it is laid out

```
Api/RestfulApiClient.cs      how to call the API: one method per endpoint, no checks
Api/RetryHandler.cs          asks again after a short outage, only when that is safe
Api/ApiResponse.cs           status and body, with a strict reader
Models/ApiObject.cs          the JSON as C# records
LocalApi/LocalApiServer.cs   the local copy of the API, with faults on request
Fixtures/ApiFixture.cs       picks local or live, loads test data, cleans up
Support/                     known issues and the writing rules, as code
TestData/*.json              request bodies
Tests/ObjectCrudTests.cs     save, read, change, delete
Tests/ObjectErrorTests.cs    requests that should be refused
Tests/ContractTests.cs       the shape of the answers
Tests/ResilienceTests.cs     outages, timeouts and repeats
Tests/RepoRulesTests.cs      the repo checks itself
```

## Commands

```bash
# one risk, for example "what if the server is down?"
dotnet test --filter "Risk=R5"

# one test
dotnet test --filter "DisplayName~TC04"

# only the known faults
dotnet test --filter "Known~OBJ"

# before a pull request
dotnet format RestfulApiDev.Tests.sln
dotnet test
```

## Write your first test

Question: *does a price keep its cents?*

1. Create `TestData/create-phone.json`:

   ```json
   {
     "name": "Practice phone",
     "data": { "color": "Blue", "price": 199.5 }
   }
   ```

2. Put this inside the class in `Tests/ObjectCrudTests.cs`:

   ```csharp
   [Trait("Risk", "R1")]
   [Fact(DisplayName = "TC23: A price keeps its cents")]
   public async Task Price_keeps_its_cents()
   {
       var phone = await fixture.CreateObjectAsync(ApiFixture.LoadRequest("create-phone.json"));

       var saved = (await fixture.Api.GetAsync(phone.Id)).As<ApiObject>();

       Assert.Equal(199.5, saved.Data!["price"].GetDouble());
   }
   ```

3. Run it alone: `dotnet test --filter "DisplayName~TC23"`
4. **Make it fail on purpose**: change `199.5` to `199` in the test and run it again. A test you have never seen fail may be checking nothing.

## Practise, from easy to hard

| Task | It is good when |
| --- | --- |
| 1. Ask for a list with one id that exists and one that does not | You decided what *should* come back before you looked |
| 2. Save a name with 10,000 letters | You wrote down whether that should be allowed, and why |
| 3. Remove `HttpMethod.Put` from `RetryHandler` | A test turns red, and you can say which user would notice |
| 4. Add `HttpMethod.Post` to `RetryHandler` | TC21 turns red, and you can explain what would happen in a shop |
| 5. Handle "too many requests" (429): wait as long as the `Retry-After` header says | `FailNext` can send the header, and a test proves the wait |
| 6. Fix OBJ-1 in the local copy | Its test turns red to tell you it looks fixed |

Tasks 3 and 4 break good code on purpose. It is the quickest way to learn what a test is for.

## Read next

- [Test strategy](docs/TEST-STRATEGY.md): the risks, the techniques, the faults we found, and what we leave out
- [Code guide](docs/CODE-GUIDE.md): the principles, weak and better code side by side, and the comment rule

## Problems

| What you see | What to do |
| --- | --- |
| `No .NET SDKs were found` | Only the runtime is installed. Install the SDK from the link above. |
| Every live test fails | The 50 requests for the day may be used up. Use the local copy, or try again tomorrow. |
| `OBJ-… looks fixed` | Good news. Remove the `KnownIssue` wrapper and the row in the strategy. |
| `An Application Control policy has blocked this file` | Windows Smart App Control blocks programs that were just built. Run the tests on GitHub instead: fork the repo and open the Actions tab. |

## Contributing

Fork the repo, make a branch, add a test, run the two commands under "before a pull request", and open a pull request. For questions, [open an issue](https://github.com/Malitthh/RestfulAPI-Automation/issues).
