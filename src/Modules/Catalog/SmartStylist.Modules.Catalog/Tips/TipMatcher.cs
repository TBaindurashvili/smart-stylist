using System.Text.RegularExpressions;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Newsletters;

namespace SmartStylist.Modules.Catalog.Tips;

/// <summary>
/// A post about a catalogue brand. ProductPage is set only when the post links to a product page on a shop that sells
/// the brand: the address is rebuilt from that shop's host and path, so tracking, affiliate and coupon parameters never
/// come along. The post's price and code are never read.
/// </summary>
public sealed record TipLead(string PostId, BrandOptions Brand, ShopOptions? Shop, Uri? ProductPage);

internal static class TipMatcher
{
    /// <summary>The lead in a post, or null when it names no catalogue brand.</summary>
    public static TipLead? Match(RedditPost post, QualityCatalogue catalogue, IReadOnlyList<ShopOptions> shops)
    {
        var brand = catalogue.FindBrand(null, post.Title);
        if (brand is null)
        {
            return null;
        }

        var brandShops = shops.Where(s => brand.Shops.Contains(s.Key) && !s.Dropped).ToList();
        foreach (var link in post.Links)
        {
            var shop = brandShops.FirstOrDefault(s => new ShopDomains(s.Key, s.BaseUrl, []).IsShopPage(link.Host));
            if (shop is null || !IsProductPage(shop, link))
            {
                continue;
            }

            var page = new UriBuilder(Uri.UriSchemeHttps, new Uri(shop.BaseUrl).Host) { Path = link.AbsolutePath }.Uri;
            return new TipLead(post.Id, brand, shop, page);
        }

        return new TipLead(post.Id, brand, null, null);
    }

    private static bool IsProductPage(ShopOptions shop, Uri link) =>
        string.IsNullOrWhiteSpace(shop.ProductUrlPattern)
            ? link.AbsolutePath.Contains("/products/", StringComparison.OrdinalIgnoreCase) // Shopify's product address
            : Regex.IsMatch(link.AbsoluteUri, shop.ProductUrlPattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
}
