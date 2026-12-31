using System.Net.Http.Json;
using System.Text;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Api;

/// <summary>One method per endpoint of the objects resource. It never decides what is right; tests do.</summary>
public sealed class RestfulApiClient : IDisposable
{
    public const int Retries = 2;
    private static readonly TimeSpan FirstPause = TimeSpan.FromMilliseconds(100);

    private readonly HttpClient _http;

    public RestfulApiClient(Uri address, TimeSpan timeout) =>
        _http = new HttpClient(new RetryHandler(Retries, FirstPause)) { BaseAddress = address, Timeout = timeout };

    public Task<ApiResponse> GetAllAsync() => SendAsync(HttpMethod.Get, "objects");

    public Task<ApiResponse> GetByIdsAsync(params string[] ids) =>
        SendAsync(HttpMethod.Get, "objects?" + string.Join("&", ids.Select(id => $"id={Uri.EscapeDataString(id)}")));

    public Task<ApiResponse> GetAsync(string id) => SendAsync(HttpMethod.Get, PathOf(id));

    public Task<ApiResponse> CreateAsync(ObjectRequest body) =>
        SendAsync(HttpMethod.Post, "objects", JsonContent.Create(body));

    /// <summary>Sends any text, so a test can send a body that is wrong on purpose.</summary>
    public Task<ApiResponse> CreateRawAsync(string body) =>
        SendAsync(HttpMethod.Post, "objects", new StringContent(body, Encoding.UTF8, "application/json"));

    public Task<ApiResponse> ReplaceAsync(string id, ObjectRequest body) =>
        SendAsync(HttpMethod.Put, PathOf(id), JsonContent.Create(body));

    public Task<ApiResponse> ChangeAsync(string id, object changes) =>
        SendAsync(HttpMethod.Patch, PathOf(id), JsonContent.Create(changes));

    public Task<ApiResponse> DeleteAsync(string id) => SendAsync(HttpMethod.Delete, PathOf(id));

    public void Dispose() => _http.Dispose();

    private static string PathOf(string id) => $"objects/{Uri.EscapeDataString(id)}";

    private async Task<ApiResponse> SendAsync(HttpMethod method, string path, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var response = await _http.SendAsync(request);
        return new ApiResponse(
            response.StatusCode,
            await response.Content.ReadAsStringAsync(),
            response.Content.Headers.ContentType?.MediaType);
    }
}
