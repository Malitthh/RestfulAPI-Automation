using System.Text.Json;

namespace RestfulApi.Automation.Models;

/// <summary>What we send: a name, and any data the caller likes.</summary>
public sealed record ObjectRequest(string Name, Dictionary<string, JsonElement> Data);

/// <summary>What comes back. The two dates are milliseconds since 1970.</summary>
public sealed record ApiObject(string Id, string Name, Dictionary<string, JsonElement>? Data, long? CreatedAt, long? UpdatedAt);

public sealed record DeleteResult(string Message);

public sealed record ApiError(string Error);
