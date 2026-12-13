using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartStylist.Modules.Catalog.Tips;

/// <summary>A post as a lead: its id, title and the web addresses it points to. Nothing else of it is kept.</summary>
public sealed record RedditPost(string Id, string Title, IReadOnlyList<Uri> Links, DateTimeOffset PostedAt);

/// <summary>Reads a subreddit listing (the JSON of /r/{name}/new) into posts.</summary>
internal static partial class RedditListing
{
    public static IReadOnlyList<RedditPost> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty("children", out var children))
        {
            throw new FormatException("Not a Reddit listing: no data.children.");
        }

        var posts = new List<RedditPost>();
        foreach (var child in children.EnumerateArray())
        {
            var post = child.GetProperty("data");
            // Removed or deleted posts are not leads, and their content must not be kept.
            if (Text(post, "removed_by_category") is not null || Text(post, "id") is not { } id || Text(post, "title") is not { } title)
            {
                continue;
            }

            var links = new List<Uri>();
            if (!Bool(post, "is_self") && Web(Text(post, "url")) is { } url)
            {
                links.Add(url);
            }

            // Text posts carry their links in the body (markdown), often several shops.
            foreach (Match match in UrlInText().Matches(Text(post, "selftext") ?? ""))
            {
                if (Web(match.Value) is { } inText && !links.Contains(inText))
                {
                    links.Add(inText);
                }
            }

            var created = post.TryGetProperty("created_utc", out var c) && c.ValueKind == JsonValueKind.Number
                ? DateTimeOffset.FromUnixTimeSeconds((long)c.GetDouble())
                : DateTimeOffset.MinValue;
            posts.Add(new RedditPost(id, System.Net.WebUtility.HtmlDecode(title), links, created));
        }

        return posts;
    }

    private static Uri? Web(string? text) =>
        Uri.TryCreate(System.Net.WebUtility.HtmlDecode(text ?? ""), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri : null;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool Bool(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    [GeneratedRegex(@"https?://[^\s\)\]\>""]+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlInText();
}
