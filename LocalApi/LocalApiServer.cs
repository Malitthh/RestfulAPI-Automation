using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.LocalApi;

/// <summary>
/// A small local copy of https://restful-api.dev. The real API allows 50 requests a day, which two or three
/// practice runs would use up. Status codes and messages were copied from the real API's answers.
/// </summary>
public sealed class LocalApiServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentDictionary<string, ApiObject> _objects = new();
    private readonly HashSet<string> _reservedIds = ["1", "2", "3"];

    public Uri Address => new(_app.Urls.Single() + "/");

    private LocalApiServer()
    {
        foreach (var name in new[] { "Google Pixel 6 Pro", "Apple iPhone 12 Mini", "Apple iPhone 12 Pro Max" })
        {
            var id = (_objects.Count + 1).ToString();
            _objects[id] = new ApiObject(id, name, null, null, null);
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.Urls.Add("http://127.0.0.1:0"); // port 0 = any free port

        _app.MapGet("/objects", (string[]? id) => _objects.Values
            .Where(o => id is not { Length: > 0 } || id.Contains(o.Id)).OrderBy(o => o.Id));
        _app.MapGet("/objects/{id}", (string id) =>
            _objects.TryGetValue(id, out var found) ? Results.Ok(found) : NotFound($"Object with id={id} was not found."));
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

    public ValueTask DisposeAsync() => _app.DisposeAsync();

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

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var saved = existing is null
            ? new ApiObject(Guid.NewGuid().ToString("N"), change!.Name ?? "", change.Data, now, null)
            : existing with
            {
                Name = change!.Name ?? (keepOldData ? existing.Name : ""),
                Data = change.Data ?? (keepOldData ? existing.Data : null),
                UpdatedAt = now,
            };
        _objects[saved.Id] = saved;
        return Results.Ok(saved);
    }

    private IResult Delete(string id)
    {
        if (_reservedIds.Contains(id))
            return Results.Json(new ApiError($"{id} is a reserved id and the data object of it cannot be deleted."), statusCode: 405);
        return _objects.TryRemove(id, out _)
            ? Results.Ok(new DeleteResult($"Object with id = {id} has been deleted."))
            : NotFound($"Object with id = {id} doesn't exist.");
    }

    private static IResult NotFound(string message) => Results.NotFound(new ApiError(message));

    private sealed record Change(string? Name, Dictionary<string, JsonElement>? Data);
}
