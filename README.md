# RestfulAPI-Automation

API tests in C# with .NET's own `HttpClient` and [xUnit](https://xunit.net), for the free practice API [restful-api.dev](https://restful-api.dev). It covers list, filter, create, read, replace, change, delete and error answers.

If you want to practise an API with a login, see [RestSharp-Automation](https://github.com/Malitthh/RestSharp-Automation).

## What you need

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check it with `dotnet --version`; it should start with `10.`
- [Git](https://git-scm.com/downloads)
- Any editor, for example [Visual Studio Code](https://code.visualstudio.com) with the C# Dev Kit extension

## Quick start

```bash
git clone https://github.com/Malitthh/RestfulAPI-Automation.git
cd RestfulAPI-Automation
dotnet test
```

You should see 10 tests pass.

To get a report you can open in a browser:

```bash
dotnet test --logger "html;LogFileName=report.html"
```

Open `TestResults/report.html`.

## Local copy or real API

The real API allows 50 requests a day, and one full run uses about 25. So by default the tests start a small local copy of it (`LocalApi/LocalApiServer.cs`), and you can run them as often as you like, even offline. Its answers were copied from the real API.

Run the same tests against the real API once or twice a day:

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

If a live run fails and the local run passes, first check whether you have used up the day's requests. If not, the real API has changed. That is a real finding.

## Project layout

```
Api/RestfulApiClient.cs      one method per endpoint, no checks
Fixtures/ApiFixture.cs       picks local or live, loads test data, cleans up
LocalApi/LocalApiServer.cs   the local copy of the API
Models/ApiObject.cs          the JSON as C# records
TestData/*.json              request bodies
Tests/ObjectCrudTests.cs     things that should work
Tests/ObjectErrorTests.cs    things that should be refused
```

## Other ways to run

```bash
# only the error tests
dotnet test --filter "Category=Negative"

# one test
dotnet test --filter "DisplayName~TC04"

# show each test name
dotnet test --logger "console;verbosity=normal"
```

## Add your own test

1. Create `TestData/create-phone.json`:

   ```json
   {
     "name": "Practice phone",
     "data": { "color": "Blue", "price": 199.5 }
   }
   ```

2. Add this inside the class in `Tests/ObjectCrudTests.cs`, then run `dotnet test`:

   ```csharp
   [Fact(DisplayName = "TC11: A phone keeps its price")]
   public async Task Phone_keeps_its_price()
   {
       var phone = await fixture.CreateObjectAsync(ApiFixture.LoadRequest("create-phone.json"));

       var saved = (await fixture.Api.GetAsync(phone.Id)).As<ApiObject>();

       Assert.Equal(199.5, saved.Data!["price"].GetDouble());
   }
   ```

## Practise

1. Send a PUT to an id that doesn't exist and check the answer.
2. Create an object with no `data`. What is saved?
3. Use a `[Theory]` to try several broken request bodies.
4. PATCH only one value inside `data`. What happens to the other values?
5. Check that an answer comes back in under two seconds.

## Problems

| What you see | What to do |
| --- | --- |
| `No .NET SDKs were found` | Only the runtime is installed. Install the SDK from the link above. |
| Every live test fails | The 50 requests for the day may be used up. Use the local copy, or try again tomorrow. |
| `An Application Control policy has blocked this file` | Windows Smart App Control blocks programs that were just built. Run the tests on GitHub instead: fork the repo and open the Actions tab. |

## Contributing

Fork the repo, make a branch, add a test, check that `dotnet test` passes, and open a pull request. For questions, [open an issue](https://github.com/Malitthh/RestfulAPI-Automation/issues).
