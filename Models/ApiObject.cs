using System.Text.Json;
using System.Text.Json.Serialization;

namespace RestfulApi.Automation.Models;

/// <summary>What we send: a name, and any data the caller likes.</summary>
public sealed record ObjectRequest(string? Name, Dictionary<string, JsonElement>? Data);

/// <summary>What comes back. The dates are milliseconds since 1970 and only come with a save.</summary>
public sealed record ApiObject(
    string Id,
    string? Name,
    Dictionary<string, JsonElement>? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? CreatedAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? UpdatedAt = null);

public sealed record DeleteResult(string Message);

public sealed record ApiError(string Error);
