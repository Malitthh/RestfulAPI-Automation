using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.LocalApi;

/// <summary>
/// A small local copy of https://restful-api.dev, which allows only 50 requests a day. Its answers were copied
/// from the real one, faults included. It can also break on request, which the real one cannot.
/// </summary>
public sealed class LocalApiServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentDictionary<string, ApiObject> _objects = new();
    private readonly HashSet<string> _reservedIds = ["1", "2", "3"];
    private readonly ConcurrentQueue<Func<HttpContext, Task>> _faults = new();
    private int _requests;

    public Uri Address => new(_app.Urls.Single() + "/");
    public int Requests => _requests;
    public int Objects => _objects.Count;

    private LocalApiServer()
    {
        foreach (var name in new[] { "Google Pixel 6 Pro", "Apple iPhone 12 Mini", "Apple iPhone 12 Pro Max" })
        {
            var id = (_objects.Count + 1).ToString();
            _objects[id] = new ApiObject(id, name, null);
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.Urls.Add("http://127.0.0.1:0"); // port 0 = any free port

        _app.Use(BreakOnRequestAsync);
        _app.MapGet("/objects", (string[]? id) => _objects.Values
            .Where(o => id is not { Length: > 0 } || id.Contains(o.Id)).OrderBy(o => o.Id));
        _app.MapGet("/objects/{id}", (string id) =>
            _objects.TryGetValue(id, out var found)
                ? Results.Ok(found)
                : NotFound($"Object with id={id} was not found."));
        _app.MapPost("/objects", async (HttpRequest request) => await SaveAsync(request, existing: null));
        _app.MapPut("/objects/{id}", (string id, HttpRequest request) => UpdateAsync(id, request, keepOldData: false));
        _app.MapPatch("/objects/{id}", (string id, HttpRequest request) => UpdateAsync(id, request, keepOldData: true));
        _app.MapDelete("/objects/{id}", Delete);
    }

    public static async Task<LocalApiServer> StartAsync()
    {
        var server = new LocalApiServer();
        await server._app.StartAsync();
        return server;
    }

    public void FailNext(int requests, HttpStatusCode status)
    {
        for (var i = 0; i < requests; i++)
        {
            _faults.Enqueue(context =>
            {
                context.Response.StatusCode = (int)status;
                return Task.CompletedTask;
            });
        }
    }

    public void NeverAnswerNext() =>
        _faults.Enqueue(context => Task.Delay(Timeout.Infinite, context.RequestAborted));

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private async Task BreakOnRequestAsync(HttpContext context, RequestDelegate next)
    {
        Interlocked.Increment(ref _requests);
        await (_faults.TryDequeue(out var fault) ? fault(context) : next(context));
    }

    private async Task<IResult> UpdateAsync(string id, HttpRequest request, bool keepOldData)
    {
        if (!_objects.TryGetValue(id, out var existing))
            return NotFound($"The Object with id = {id} doesn't exist.");
        return await SaveAsync(request, existing, keepOldData);
    }

    private async Task<IResult> SaveAsync(HttpRequest request, ApiObject? existing, bool keepOldData = false)
    {
        Change? change;
        try
        {
            change = await JsonSerializer.DeserializeAsync<Change>(request.Body, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return Results.BadRequest(new ApiError("Invalid request body"));
        }

        var saved = new ApiObject(
            existing?.Id ?? Guid.NewGuid().ToString("N"),
            change!.Name?.ToString() ?? (keepOldData ? existing?.Name : null),
            change.Data ?? (keepOldData ? existing?.Data : null));
        _objects[saved.Id] = saved;

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return Results.Ok(existing is null ? saved with { CreatedAt = now } : saved with { UpdatedAt = now });
    }

    private IResult Delete(string id)
    {
        if (_reservedIds.Contains(id))
        {
            return Results.Json(
                new ApiError($"{id} is a reserved id and the data object of it cannot be deleted."),
                statusCode: StatusCodes.Status405MethodNotAllowed);
        }

        return _objects.TryRemove(id, out _)
            ? Results.Ok(new DeleteResult($"Object with id = {id} has been deleted."))
            : NotFound($"Object with id = {id} doesn't exist.");
    }

    private static IResult NotFound(string message) => Results.NotFound(new ApiError(message));

    // The real API also takes a number as a name and saves it as text.
    private sealed record Change(JsonElement? Name, Dictionary<string, JsonElement>? Data);
}
