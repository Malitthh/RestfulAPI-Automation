using System.Diagnostics;
using System.Net;
using RestfulApi.Automation.Api;
using RestfulApi.Automation.LocalApi;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Tests;

/// <summary>
/// What our client does when the server has a bad day. These always use the local copy,
/// because a real server does not break when you ask it to.
/// </summary>
[Trait("Category", "Resilience")]
public sealed class ResilienceTests : IAsyncLifetime
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromSeconds(1);
    private static readonly ObjectRequest AnyObject = new("Resilience", null);

    private LocalApiServer _server = null!;
    private RestfulApiClient _api = null!;

    public async Task InitializeAsync()
    {
        _server = await LocalApiServer.StartAsync();
        _api = new RestfulApiClient(_server.Address, ShortTimeout);
    }

    public async Task DisposeAsync()
    {
        _api.Dispose();
        await _server.DisposeAsync();
    }

    [Trait("Risk", "R5")]
    [Theory(DisplayName = "TC17: A short outage is hidden from the caller")]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task Short_outage_is_hidden(HttpStatusCode fault)
    {
        _server.FailNext(RestfulApiClient.Retries, fault);

        var response = await _api.GetAsync("1");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(RestfulApiClient.Retries + 1, _server.Requests);
    }

    [Trait("Risk", "R5")]
    [Fact(DisplayName = "TC18: A long outage is reported, not repeated for ever")]
    public async Task Long_outage_is_reported()
    {
        _server.FailNext(10, HttpStatusCode.ServiceUnavailable);

        var response = await _api.GetAsync("1");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.Status);
        Assert.Equal(RestfulApiClient.Retries + 1, _server.Requests);
    }

    [Trait("Risk", "R5")]
    [Fact(DisplayName = "TC19: A server that never answers does not hang the client")]
    public async Task Silent_server_ends_in_a_timeout()
    {
        _server.NeverAnswerNext();
        var watch = Stopwatch.StartNew();

        await Assert.ThrowsAsync<TaskCanceledException>(() => _api.GetAsync("1"));

        Assert.InRange(watch.Elapsed, ShortTimeout / 2, ShortTimeout * 5);
    }

    [Trait("Risk", "R5")]
    [Fact(DisplayName = "TC20: A clear 'not found' is not asked again")]
    public async Task Final_answers_are_not_repeated()
    {
        await _api.GetAsync("no-such-id");

        Assert.Equal(1, _server.Requests);
    }

    [Trait("Risk", "R6")]
    [Fact(DisplayName = "TC21: A failed create is never sent twice")]
    public async Task Create_is_not_repeated()
    {
        var before = _server.Objects;
        _server.FailNext(1, HttpStatusCode.ServiceUnavailable);

        var response = await _api.CreateAsync(AnyObject);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.Status);
        Assert.Equal(1, _server.Requests);
        Assert.Equal(before, _server.Objects);
    }

    [Trait("Risk", "R6")]
    [Fact(DisplayName = "TC22: A repeated replace saves one object, once")]
    public async Task Replace_can_be_repeated()
    {
        var created = (await _api.CreateAsync(AnyObject)).As<ApiObject>();
        var before = _server.Objects;
        _server.FailNext(1, HttpStatusCode.ServiceUnavailable);

        var response = await _api.ReplaceAsync(created.Id, AnyObject with { Name = "Replaced" });

        Assert.Equal("Replaced", response.As<ApiObject>().Name);
        Assert.Equal(before, _server.Objects);
    }
}
