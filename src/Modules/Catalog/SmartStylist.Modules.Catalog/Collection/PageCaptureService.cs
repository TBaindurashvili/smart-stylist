using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Newsletters;
using SmartStylist.Modules.Catalog.Persistence;
using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>A product page as seen in the user's own browser. Html only needs the page's structured data.</summary>
public sealed record PageCapture(string Url, string Html);

public enum PageCaptureStatus
{
    Saved,
    UnknownShop,
    NoPrice,

    /// <summary>The page had prices, but the sanity check refused all of them (e.g. a sold-out placeholder).</summary>
    Refused,

    /// <summary>A page the app read itself was priced in another currency than the shop's (its site for another country).</summary>
    OtherCurrency,
}

public sealed record CapturedSize(string Label, decimal Price, bool? InStock);

/// <summary>
/// What the browser extension shows for a page. LowestPrice and DaysTracked cover every source of prices; Verdict,
/// Headline and UsualPrice are the same judgement the Deals page makes, on the product's daily lowest price.
/// </summary>
public sealed record PageCaptureResult(
    PageCaptureStatus Status,
    string? Shop = null,
    string? Title = null,
    decimal? Price = null,
    decimal? ListPrice = null,
    string? Currency = null,
    decimal? LowestPrice = null,
    int DaysTracked = 0,
    IReadOnlyList<CapturedSize>? Sizes = null,
    long? ProductId = null,
    DealVerdict? Verdict = null,
    string? Headline = null,
    decimal? UsualPrice = null);

/// <summary>
/// Stores the price of a product page the user opened. The shop sees a normal visitor, so this also works
/// for shops that block the collectors. The page is parsed the same way a crawled page is.
/// </summary>
public sealed class PageCaptureService(CatalogDbContext db, PriceWriter writer)
{
    public Task<PageCaptureResult> CaptureAsync(PageCapture capture, CancellationToken cancellationToken) =>
        CaptureAsync(capture, PriceSource.Extension, cancellationToken);

    /// <param name="source">Extension for pages the user opened; Crawl for the browser watch, which reads the same page itself.</param>
    internal async Task<PageCaptureResult> CaptureAsync(PageCapture capture, PriceSource source, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(capture.Url, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            return new PageCaptureResult(PageCaptureStatus.UnknownShop);
        }

        var shops = await db.Shops.ToListAsync(cancellationToken);
        var shop = shops.FirstOrDefault(s => new ShopDomains(s.Key, s.BaseUrl, []).IsShopPage(url.Host));
        if (shop is null)
        {
            return new PageCaptureResult(PageCaptureStatus.UnknownShop);
        }

        var scraped = JsonLdProductParser.Parse(capture.Html, url, shop.Currency);
        if (scraped is null)
        {
            return new PageCaptureResult(PageCaptureStatus.NoPrice, shop.Name);
        }

        if (source == PriceSource.Crawl && JsonLdCollector.OtherCurrency(scraped, shop.Currency) is not null)
        {
            return new PageCaptureResult(PageCaptureStatus.OtherCurrency, shop.Name, scraped.Title);
        }

        var written = await writer.WriteAsync(shop, [scraped], source, cancellationToken);
        if (written.Saved is not [var (product, kept)])
        {
            return new PageCaptureResult(PageCaptureStatus.Refused, shop.Name, scraped.Title);
        }

        var cheapest = kept.MinBy(o => o.Price)!;
        var daily = await db.PriceSnapshots
            .Where(s => s.ProductId == product.Id && s.Currency == cheapest.Currency)
            .GroupBy(s => s.ObservedOn)
            .Select(g => new { Day = g.Key, Price = g.Min(s => s.Price), OnSale = g.Any(s => s.ListPrice > s.Price), Seen = g.Max(s => s.SeenCount) })
            .OrderBy(d => d.Day)
            .ToListAsync(cancellationToken);

        var today = daily[^1];
        var earlier = daily.Take(daily.Count - 1).Select(d => new PricePoint(d.Day, d.Price, d.OnSale)).ToList();
        var seenTwice = today.Seen >= 2 || (daily.Count > 1 && daily[^2].Day == today.Day.AddDays(-1) && daily[^2].Price == cheapest.Price);
        var assessment = DealsReport.RequireSecondRead(DealsReport.Assess(earlier, cheapest.Price, cheapest.ListPrice, cheapest.Currency), seenTwice);

        return new PageCaptureResult(
            PageCaptureStatus.Saved,
            shop.Name,
            scraped.Title,
            cheapest.Price,
            cheapest.ListPrice,
            cheapest.Currency,
            daily.Min(d => d.Price),
            daily.Count,
            kept.Where(o => o.SizeLabel is not null).Select(o => new CapturedSize(o.SizeLabel!, o.Price, o.InStock)).ToList(),
            product.Id,
            assessment.Verdict,
            DealHeadline.Line(assessment, cheapest.Price, cheapest.Currency),
            assessment.UsualPrice);
    }
}
