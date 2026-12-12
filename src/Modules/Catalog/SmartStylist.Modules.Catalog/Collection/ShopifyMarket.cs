namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>
/// Shopify Markets prices a page by the visitor's country: from Georgia a USD store shows lari. Shopify's market deep
/// link (<c>?country=US</c>) asks for one country's prices, so a run from Georgia reads the same currency as the US
/// runner. The country follows the store's configured currency.
/// </summary>
internal static class ShopifyMarket
{
    private static readonly Dictionary<string, string> CountryByCurrency = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = "US",
        ["GBP"] = "GB",
        ["AUD"] = "AU",
        ["CAD"] = "CA",
    };

    /// <summary>The URL with <c>country=</c> added for the store's currency; unchanged for a currency without one country (EUR).</summary>
    public static Uri Localized(Uri url, string currency)
    {
        if (!CountryByCurrency.TryGetValue(currency, out var country))
        {
            return url;
        }

        var builder = new UriBuilder(url);
        builder.Query = builder.Query.Length > 1 ? $"{builder.Query[1..]}&country={country}" : $"country={country}";
        return builder.Uri;
    }
}
