using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Catalogue;

/// <summary>A real product photo for a catalogue brand, so the style quiz shows what the brand makes.</summary>
public sealed record BrandPicture(string Brand, string ImageUrl, string Title);

/// <summary>The most recently seen product with a photo, per catalogue brand.</summary>
public sealed class BrandPictures(CatalogDbContext db, QualityCatalogue catalogue)
{
    /// <summary>Enough recent products to find a photo for most brands without reading the whole table.</summary>
    private const int Scan = 3000;

    /// <param name="fits">Whether a product (its title and address) is for the person looking, so a man's board doesn't
    /// show a brand's women's tee; null takes any adult piece.</param>
    public async Task<IReadOnlyDictionary<string, BrandPicture>> LatestAsync(CancellationToken cancellationToken, Func<string, bool>? fits = null)
    {
        var products = await db.Products.AsNoTracking()
            .Where(p => p.ImageUrl != null && p.ImageUrl != "" && !p.Shop.Dropped)
            .OrderByDescending(p => p.Id)
            .Take(Scan)
            .Select(p => new { p.Brand, p.Title, p.Url, p.ImageUrl, ShopKey = p.Shop.Key })
            .ToListAsync(cancellationToken);

        // A shop that only one catalogue brand sells through is that brand's own store.
        var ownStores = catalogue.Brands
            .SelectMany(b => b.Shops.Select(shop => (Shop: shop, Brand: b)))
            .GroupBy(x => x.Shop, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Brand, StringComparer.OrdinalIgnoreCase);

        var pictures = new Dictionary<string, BrandPicture>(StringComparer.OrdinalIgnoreCase);
        // A brand's picture is one of its adult clothes, never a kids' shoe or a candle.
        foreach (var p in products.Where(p => !Reporting.AdultClothing.IsNot(p.Title, p.Url) && (fits is null || fits($"{p.Title} {p.Url}"))))
        {
            var brand = catalogue.FindBrand(p.Brand, p.Title) ?? ownStores.GetValueOrDefault(p.ShopKey);
            if (brand is not null && !pictures.ContainsKey(brand.Name))
            {
                pictures[brand.Name] = new BrandPicture(brand.Name, p.ImageUrl!, p.Title);
            }
        }

        return pictures;
    }
}
