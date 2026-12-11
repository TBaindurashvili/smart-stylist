using System.Net;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>
/// Plain HTTP requests to shops, only where the shop's robots.txt allows them. A shop with an Egress goes out through it (a US proxy); a page that redirects to the
/// shop's site for another country is retried once through Catalog:GeoRetryEgress, or reported as geo-blocked.
/// </summary>
internal sealed class HttpPageFetcher(HttpClient httpClient, EgressRouter egress, RobotsCache robots) : IPageFetcher
{
    public const string ClientName = "catalog";

    /// <summary>Longest we wait when a shop answers 429 Too Many Requests before trying once more.</summary>
    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(30);

    public async Task<string> GetPageAsync(Uri url, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(url, cancellationToken);
        var page = await response.Content.ReadAsStringAsync(cancellationToken);

        // Some walls answer 200 with a challenge page: name them instead of parsing the challenge as a product page.
        if (BotWall.ChallengePage(page) is { } vendor)
        {
            throw new BlockedByBotWallException(vendor, (int)response.StatusCode, url);
        }

        return page;
    }

    public async Task<byte[]> GetFileAsync(Uri url, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(url, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(Uri url, CancellationToken cancellationToken)
    {
        if (!await robots.IsAllowedAsync(url, cancellationToken))
        {
            throw new DisallowedByRobotsException(url);
        }

        var route = egress.EgressFor(url);
        var response = await SendViaAsync(route, url, cancellationToken);
        if (response.IsSuccessStatusCode && GeoRedirect.Detect(url, response.RequestMessage?.RequestUri) is { } landed)
        {
            response.Dispose();
            if (route is not null || egress.GeoRetryEgress is not { } retry)
            {
                throw new GeoRedirectedException(url, landed);
            }

            route = retry;
            response = await SendViaAsync(route, url, cancellationToken);
            if (response.IsSuccessStatusCode && GeoRedirect.Detect(url, response.RequestMessage?.RequestUri) is { } again)
            {
                response.Dispose();
                throw new GeoRedirectedException(url, again);
            }
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var vendor = BotWall.Detect((int)response.StatusCode, Headers(response), body);
            if (vendor is not null)
            {
                throw new BlockedByBotWallException(vendor, (int)response.StatusCode, url);
            }

            response.EnsureSuccessStatusCode();
            return response;
        }
    }

    private async Task<HttpResponseMessage> SendViaAsync(string? route, Uri url, CancellationToken cancellationToken)
    {
        var response = await GetAsync(route, url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            // Honour the shop's rate limit once; a second 429 means it does not want us right now.
            // A Retry-After date already past gives a negative wait: clamp it, Task.Delay refuses negative times.
            var wait = TimeSpan.FromTicks(Math.Clamp((RetryAfter(response) ?? TimeSpan.FromSeconds(10)).Ticks, 0, MaxRetryAfter.Ticks));
            response.Dispose();
            await Task.Delay(wait, cancellationToken);
            response = await GetAsync(route, url, cancellationToken);
        }

        return response;
    }

    /// <summary>Two tries in all for a passing network fault: no answer, a timeout, or a 502/504 from a gateway.</summary>
    private const int MaxAttempts = 2;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private async Task<HttpResponseMessage> GetAsync(string? route, Uri url, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var response = route is null ? await httpClient.GetAsync(url, cancellationToken) : await egress.GetAsync(route, url, cancellationToken);
                if (attempt == MaxAttempts || response.StatusCode is not (HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout))
                {
                    return response;
                }

                response.Dispose();
            }
            catch (Exception ex) when (attempt < MaxAttempts && !cancellationToken.IsCancellationRequested
                                       && ex is HttpRequestException { StatusCode: null } or TaskCanceledException)
            {
                // Falls through to the retry below.
            }

            await Task.Delay(RetryDelay, cancellationToken);
        }
    }

    private static Dictionary<string, string> Headers(HttpResponseMessage response) =>
        response.Headers.Concat(response.Content.Headers)
            .GroupBy(h => h.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => string.Join(", ", g.First().Value), StringComparer.OrdinalIgnoreCase);

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter switch
        {
            { Delta: { } delta } => delta,
            { Date: { } date } => date - DateTimeOffset.UtcNow,
            _ => null,
        };
}
