using System.Text.RegularExpressions;

namespace SmartStylist.Modules.Catalog.Reporting;

/// <summary>
/// Shops also sell children's clothes, bedding, candles and skin care. Their prices are kept, but they are never shown
/// as deals or picks: Wearworth dresses adults. Read from the product's address and title, by whole words.
/// </summary>
public static partial class AdultClothing
{
    public static bool IsNot(string title, string url) =>
        NotAdultTitle().IsMatch(title) || NotAdultPath().IsMatch(Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url);

    [GeneratedRegex(@"\b(kids?|kid's|teens?|toddlers?|baby|babies|infants?|boys|girls|candles?|duvet|comforter|pillow covers?|sheet set|fitted sheet|night cream|serum|moisturi[sz]er)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NotAdultTitle();

    [GeneratedRegex(@"/(home|baby[^/]*|kids?|[^/]*-kids|beauty[^/]*|health[^/]*)/|/(boys|girls|kids|baby)-", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NotAdultPath();
}
