using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Api;

/// <summary>A response with its body already read. As&lt;T&gt;() fails loudly when the body is not what was expected.</summary>
public sealed record ApiResponse(HttpStatusCode Status, string Body)
{
    public T As<T>() => JsonSerializer.Deserialize<T>(Body, JsonSerializerOptions.Web)
        ?? throw new JsonException($"Expected {typeof(T).Name} but the body was: {Body}");
}

/// <summary>One method per endpoint of the objects resource.</summary>
public sealed class RestfulApiClient(HttpClient http)
{
    public Task<ApiResponse> GetAllAsync() => SendAsync(HttpMethod.Get, "objects");

    public Task<ApiResponse> GetByIdsAsync(params string[] ids) =>
        SendAsync(HttpMethod.Get, "objects?" + string.Join("&", ids.Select(id => $"id={id}")));

    public Task<ApiResponse> GetAsync(string id) => SendAsync(HttpMethod.Get, $"objects/{id}");

    public Task<ApiResponse> CreateAsync(ObjectRequest body) =>
        SendAsync(HttpMethod.Post, "objects", JsonContent.Create(body));

    public Task<ApiResponse> CreateRawAsync(string body) =>
        SendAsync(HttpMethod.Post, "objects", new StringContent(body, Encoding.UTF8, "application/json"));

    public Task<ApiResponse> ReplaceAsync(string id, ObjectRequest body) =>
        SendAsync(HttpMethod.Put, $"objects/{id}", JsonContent.Create(body));

    public Task<ApiResponse> ChangeAsync(string id, object changes) =>
        SendAsync(HttpMethod.Patch, $"objects/{id}", JsonContent.Create(changes));

    public Task<ApiResponse> DeleteAsync(string id) => SendAsync(HttpMethod.Delete, $"objects/{id}");

    private async Task<ApiResponse> SendAsync(HttpMethod method, string path, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var response = await http.SendAsync(request);
        return new ApiResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
