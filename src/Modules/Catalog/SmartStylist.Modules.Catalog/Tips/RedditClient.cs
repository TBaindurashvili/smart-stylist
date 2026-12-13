using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace SmartStylist.Modules.Catalog.Tips;

/// <summary>Reddit's Data API with application-only OAuth: one token request, then one listing request.</summary>
public interface IRedditClient
{
    Task<IReadOnlyList<RedditPost>> NewPostsAsync(CancellationToken cancellationToken);
}

internal sealed class RedditClient(HttpClient http, IOptions<TipOptions> options) : IRedditClient
{
    public const string ClientName = "reddit";

    public async Task<IReadOnlyList<RedditPost>> NewPostsAsync(CancellationToken cancellationToken)
    {
        var tips = options.Value;
        var token = await TokenAsync(tips, cancellationToken);
        var url = $"https://oauth.reddit.com/r/{tips.Subreddit}/new?limit={Math.Clamp(tips.Posts, 1, 100)}&raw_json=1";
        var json = await SendAsync(() =>
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return request;
        }, tips, cancellationToken);
        return RedditListing.Parse(json);
    }

    private async Task<string> TokenAsync(TipOptions tips, CancellationToken cancellationToken)
    {
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{tips.ClientId}:{tips.ClientSecret}"));
        var json = await SendAsync(() => new HttpRequestMessage(HttpMethod.Post, "https://www.reddit.com/api/v1/access_token")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Basic", basic) },
            Content = new FormUrlEncodedContent([new("grant_type", "client_credentials")]),
        }, tips, cancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("access_token", out var token) && token.GetString() is { Length: > 0 } value
            ? value
            : throw new HttpRequestException("Reddit gave no access token: check Tips:ClientId and Tips:ClientSecret, and that the app is approved.");
    }

    /// <summary>One try more after a 429 or a server error, waiting what Reddit asks (at most 30 s).</summary>
    private async Task<string> SendAsync(Func<HttpRequestMessage> build, TipOptions tips, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = build();
            // Reddit's rule: <platform>:<app id>:<version> (by /u/<username>); generic agents are blocked.
            request.Headers.TryAddWithoutValidation("User-Agent", $"server:wearworth-tips:1.0 (by /u/{tips.Username ?? "unknown"})");
            using var response = await http.SendAsync(request, cancellationToken);
            var retry = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
            if (response.IsSuccessStatusCode || !retry || attempt == 2)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                return response.IsSuccessStatusCode
                    ? body
                    : throw new HttpRequestException($"Reddit answered {(int)response.StatusCode} {response.ReasonPhrase} for {request.RequestUri?.AbsolutePath}.");
            }

            var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5);
            await Task.Delay(wait > TimeSpan.FromSeconds(30) ? TimeSpan.FromSeconds(30) : wait, cancellationToken);
        }
    }
}
