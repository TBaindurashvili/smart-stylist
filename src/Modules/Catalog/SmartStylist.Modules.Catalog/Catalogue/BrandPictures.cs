using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Catalogue;

/// <summary>A real product photo for a catalogue brand, so the style quiz shows what the brand makes.</summary>
public sealed record BrandPicture(string Brand, string ImageUrl, string Title, long ProductId = 0);

/// <summary>Recently seen products with a photo, by catalogue brand.</summary>
public sealed class BrandPictures(CatalogDbContext db, QualityCatalogue catalogue)
{
    /// <summary>Enough recent products to find a photo for most brands without reading the whole table.</summary>
    private const int Scan = 3000;

    /// <summary>The most recently seen product with a photo, per catalogue brand.</summary>
    /// <param name="fits">Whether a product (its title and address) is for the person looking, so a man's board doesn't
    /// show a brand's women's tee; null takes any adult piece.</param>
    public async Task<IReadOnlyDictionary<string, BrandPicture>> LatestAsync(CancellationToken cancellationToken, Func<string, bool>? fits = null)
    {
        var pictures = new Dictionary<string, BrandPicture>(StringComparer.OrdinalIgnoreCase);
        foreach (var picture in await RecentAsync(cancellationToken, fits))
        {
            pictures.TryAdd(picture.Brand, picture);
        }

        return pictures;
    }

    /// <summary>Recently seen adult clothes with a photo on a catalogue brand, newest first (My wardrobe's "Buy next" photos).</summary>
    public async Task<IReadOnlyList<BrandPicture>> RecentAsync(CancellationToken cancellationToken, Func<string, bool>? fits = null)
    {
        var products = await db.Products.AsNoTracking()
            .Where(p => p.ImageUrl != null && p.ImageUrl != "" && !p.Shop.Dropped)
            .OrderByDescending(p => p.Id)
            .Take(Scan)
            .Select(p => new { p.Id, p.Brand, p.Title, p.Url, p.ImageUrl, ShopKey = p.Shop.Key })
            .ToListAsync(cancellationToken);

        // A shop that only one catalogue brand sells through is that brand's own store.
        var ownStores = catalogue.Brands
            .SelectMany(b => b.Shops.Select(shop => (Shop: shop, Brand: b)))
            .GroupBy(x => x.Shop, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Brand, StringComparer.OrdinalIgnoreCase);

        // A brand's picture is one of its adult clothes, never a kids' shoe or a candle.
        return products
            .Where(p => !Reporting.AdultClothing.IsNot(p.Title, p.Url) && (fits is null || fits($"{p.Title} {p.Url}")))
            .Select(p => (catalogue.FindBrand(p.Brand, p.Title) ?? ownStores.GetValueOrDefault(p.ShopKey)) is { } brand
                ? new BrandPicture(brand.Name, p.ImageUrl!, p.Title, p.Id)
                : null)
            .OfType<BrandPicture>()
            .ToList();
    }
}
