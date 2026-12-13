namespace SmartStylist.Modules.Catalog.Tips;

/// <summary>
/// Deal tips from r/frugalmalefashion, read through Reddit's Data API (OAuth). Reddit blocks traffic without OAuth and
/// closed its RSS feeds on 2026-11-13, so nothing is read until an approved app's id and secret are set.
/// </summary>
public sealed class TipOptions
{
    public const string SectionName = "Tips";

    public string Subreddit { get; set; } = "frugalmalefashion";

    /// <summary>Newest posts read per run (Reddit allows up to 100 per request).</summary>
    public int Posts { get; set; } = 100;

    /// <summary>The approved Reddit app's client id. Set with user-secrets or Tips__Reddit__ClientId; empty = tips off.</summary>
    public string? ClientId { get; set; }

    /// <summary>The app's secret. Never in appsettings.json.</summary>
    public string? ClientSecret { get; set; }

    /// <summary>The Reddit account that registered the app; Reddit asks for it in the User-Agent.</summary>
    public string? Username { get; set; }

    public bool Configured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
