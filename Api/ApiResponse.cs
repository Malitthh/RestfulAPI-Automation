using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RestfulApi.Automation.Api;

/// <summary>A response with its body already read.</summary>
public sealed record ApiResponse(HttpStatusCode Status, string Body, string? ContentType)
{
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        NumberHandling = JsonNumberHandling.Strict,
    };

    /// <summary>Reads the body as a contract: a missing field, an extra field or a wrong type is an error.</summary>
    public T As<T>()
    {
        try
        {
            return JsonSerializer.Deserialize<T>(Body, Strict)!;
        }
        catch (JsonException error)
        {
            throw new JsonException($"The body is not a {typeof(T).Name}. {error.Message} Body: {Body}", error);
        }
    }
}
