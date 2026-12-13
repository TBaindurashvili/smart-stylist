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

    /// <summary>robots.txt gave no answer (server error, rate limit, network): nothing is fetched from the host this run.</summary>
    public static readonly RobotsRules Unreadable = new([(false, "/")]) { CouldNotRead = true };

    public bool CouldNotRead { get; private init; }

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
        || (await RulesAsync(url, cancellationToken)).IsAllowed(url.PathAndQuery);

    /// <summary>Throws <see cref="DisallowedByRobotsException"/> when the host's robots.txt does not allow the URL.</summary>
    public async Task EnsureAllowedAsync(Uri url, CancellationToken cancellationToken)
    {
        if (url.AbsolutePath.Equals("/robots.txt", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var rules = await RulesAsync(url, cancellationToken);
        if (!rules.IsAllowed(url.PathAndQuery))
        {
            throw new DisallowedByRobotsException(url, rules.CouldNotRead);
        }
    }

    private Task<RobotsRules> RulesAsync(Uri url, CancellationToken cancellationToken) =>
        _hosts.GetOrAdd(url.GetLeftPart(UriPartial.Authority), root => ReadWithRetryAsync(new Uri(root), cancellationToken));

    /// <summary>One retry after a short pause: a single network blip must not shut a store out for the whole run.</summary>
    private async Task<RobotsRules> ReadWithRetryAsync(Uri root, CancellationToken cancellationToken)
    {
        var rules = await ReadAsync(root, cancellationToken);
        if (!rules.CouldNotRead)
        {
            return rules;
        }

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        return await ReadAsync(root, cancellationToken);
    }

    /// <summary>
    /// A missing robots.txt (4xx) allows everything; a rate limit (429), a server error or no answer allows nothing for
    /// now, as RFC 9309 says.
    /// </summary>
    private async Task<RobotsRules> ReadAsync(Uri root, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClients.CreateClient(HttpPageFetcher.ClientName).GetAsync(new Uri(root, "/robots.txt"), cancellationToken);
            var status = (int)response.StatusCode;
            if (status is >= 400 and < 500 && status != 429)
            {
                return RobotsRules.AllowAll;
            }

            return response.IsSuccessStatusCode
                ? RobotsRules.Parse(await response.Content.ReadAsStringAsync(cancellationToken))
                : RobotsRules.Unreadable;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return RobotsRules.Unreadable;
        }
    }
}

public sealed class DisallowedByRobotsException(Uri url, bool robotsUnreadable = false)
    : HttpRequestException(robotsUnreadable
        ? $"robots.txt of {url.Host} could not be read (blocked, rate-limited or down): {url.AbsolutePath} not fetched."
        : $"robots.txt of {url.Host} disallows {url.AbsolutePath}: not fetched.", null, HttpStatusCode.Forbidden);
