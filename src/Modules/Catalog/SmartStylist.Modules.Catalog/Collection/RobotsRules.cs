using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>
/// The Allow and Disallow lines of a robots.txt that apply to every robot (User-agent: *). The longest matching rule
/// wins and Allow wins a tie, as Google reads them; "*" matches anything and "$" ends the path.
/// </summary>
public sealed class RobotsRules
{
    public static readonly RobotsRules AllowAll = new([]);

    public static readonly RobotsRules DisallowAll = new([(false, "/")]);

    private readonly IReadOnlyList<(bool Allow, string Path, Regex Pattern)> _rules;

    private RobotsRules(IEnumerable<(bool Allow, string Path)> rules) =>
        _rules = rules.Where(r => r.Path.Length > 0).Select(r => (r.Allow, r.Path, ToRegex(r.Path))).ToList();

    public static RobotsRules Parse(string robotsTxt)
    {
        var rules = new List<(bool, string)>();
        var groupAgents = new List<string>();
        var inRules = false;
        foreach (var raw in robotsTxt.Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            var colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            if (key == "user-agent")
            {
                if (inRules)
                {
                    // A User-agent after rules starts a new group.
                    groupAgents.Clear();
                    inRules = false;
                }

                groupAgents.Add(value);
            }
            else if (key is "allow" or "disallow")
            {
                inRules = true;
                if (groupAgents.Contains("*"))
                {
                    rules.Add((key == "allow", value));
                }
            }
        }

        return new RobotsRules(rules);
    }

    /// <param name="pathAndQuery">e.g. "/products.json?limit=5".</param>
    public bool IsAllowed(string pathAndQuery)
    {
        var match = _rules.Where(r => r.Pattern.IsMatch(pathAndQuery))
            .OrderByDescending(r => r.Path.Length)
            .ThenByDescending(r => r.Allow)
            .FirstOrDefault();
        return match.Path is null || match.Allow;
    }

    private static Regex ToRegex(string path) =>
        new("^" + Regex.Escape(path).Replace(@"\*", ".*").Replace(@"\$", "$"), RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
}

/// <summary>Each shop host's robots.txt, read once per run and kept for the rest of it.</summary>
public sealed class RobotsCache(IHttpClientFactory httpClients)
{
    private readonly ConcurrentDictionary<string, Task<RobotsRules>> _hosts = new(StringComparer.OrdinalIgnoreCase);

    public async Task<bool> IsAllowedAsync(Uri url, CancellationToken cancellationToken) =>
        url.AbsolutePath.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase)
        || (await _hosts.GetOrAdd(url.GetLeftPart(UriPartial.Authority), root => ReadAsync(new Uri(root), cancellationToken))).IsAllowed(url.PathAndQuery);

    /// <summary>A missing robots.txt (4xx) allows everything; a server error or no answer allows nothing for now.</summary>
    private async Task<RobotsRules> ReadAsync(Uri root, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClients.CreateClient(HttpPageFetcher.ClientName).GetAsync(new Uri(root, "/robots.txt"), cancellationToken);
            if ((int)response.StatusCode is >= 400 and < 500)
            {
                return RobotsRules.AllowAll;
            }

            return response.IsSuccessStatusCode
                ? RobotsRules.Parse(await response.Content.ReadAsStringAsync(cancellationToken))
                : RobotsRules.DisallowAll;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return RobotsRules.DisallowAll;
        }
    }
}

public sealed class DisallowedByRobotsException(Uri url)
    : HttpRequestException($"robots.txt of {url.Host} disallows {url.AbsolutePath}: not fetched.", null, HttpStatusCode.Forbidden);
