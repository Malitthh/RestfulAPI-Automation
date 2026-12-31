using System.Net;

namespace RestfulApi.Automation.Api;

/// <summary>
/// Hides a short outage by asking again, with a longer pause each time.
/// Only methods that are safe to repeat are repeated: a second POST could create a second object.
/// </summary>
public sealed class RetryHandler(int retries, TimeSpan firstPause) : DelegatingHandler(new SocketsHttpHandler())
{
    private static readonly HttpMethod[] SafeToRepeat = [HttpMethod.Get, HttpMethod.Put, HttpMethod.Delete];

    private static readonly HttpStatusCode[] ShortOutage =
        [HttpStatusCode.BadGateway, HttpStatusCode.ServiceUnavailable, HttpStatusCode.GatewayTimeout];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        var attempts = SafeToRepeat.Contains(request.Method) ? retries + 1 : 1;
        for (var attempt = 1; ; attempt++)
        {
            var response = await base.SendAsync(request, stop);
            if (attempt == attempts || !ShortOutage.Contains(response.StatusCode))
                return response;

            response.Dispose();
            await Task.Delay(firstPause * Math.Pow(2, attempt - 1), stop);
        }
    }
}
