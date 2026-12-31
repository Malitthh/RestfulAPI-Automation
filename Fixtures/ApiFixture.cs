using System.Net;
using System.Text.Json;
using RestfulApi.Automation.Api;
using RestfulApi.Automation.LocalApi;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Fixtures;

/// <summary>
/// Connects the tests to the local copy of the API, or to the real one when API_TARGET=live.
/// Deletes everything the tests created when the class is finished.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private static readonly Uri LiveAddress = new("https://api.restful-api.dev/");
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly List<string> _created = [];
    private LocalApiServer? _server;

    public RestfulApiClient Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var target = Environment.GetEnvironmentVariable("API_TARGET") ?? "local";
        Uri address;
        switch (target)
        {
            case "live":
                address = LiveAddress;
                break;
            case "local":
                _server = await LocalApiServer.StartAsync();
                address = _server.Address;
                break;
            default:
                throw new InvalidOperationException($"API_TARGET is '{target}'. Use 'local' or 'live'.");
        }

        Api = new RestfulApiClient(address, Patience);
    }

    /// <summary>Loads a request from TestData and gives it a unique name.</summary>
    public static ObjectRequest LoadRequest(string fileName)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", fileName));
        var request = JsonSerializer.Deserialize<ObjectRequest>(json, JsonSerializerOptions.Web)!;
        return request with { Name = $"{request.Name} {Guid.NewGuid():N}" };
    }

    public async Task<ApiObject> CreateObjectAsync(ObjectRequest request)
    {
        var response = await Api.CreateAsync(request);
        Assert.True(response.Status == HttpStatusCode.OK, $"Create failed: {(int)response.Status} {response.Body}");
        return DeleteLater(response.As<ApiObject>());
    }

    public ApiObject DeleteLater(ApiObject created)
    {
        _created.Add(created.Id);
        return created;
    }

    /// <summary>Call this after a test has deleted its own object, so clean-up does not try again.</summary>
    public void AlreadyDeleted(string id) => _created.Remove(id);

    public async Task DisposeAsync()
    {
        foreach (var id in _created)
            await Api.DeleteAsync(id);
        Api.Dispose();
        if (_server is not null)
            await _server.DisposeAsync();
    }
}
