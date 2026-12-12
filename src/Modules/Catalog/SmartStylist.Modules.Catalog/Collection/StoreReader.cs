using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>The three ways the app reads a store's products without an affiliate feed, best first.</summary>
public enum ReadMethod
{
    /// <summary>Shopify's public /products.json: every product, size, price and "compare at" price.</summary>
    ShopifyJson,

    /// <summary>schema.org Product data (JSON-LD, microdata, embedded state) on a product page.</summary>
    JsonLd,

    /// <summary>The store's sale emails, read by a small model into fixed fields and checked against the text.</summary>
    Email,
}

public enum MethodResult
{
    Works,

    /// <summary>The store refuses automated visits (named bot wall) or redirects by country.</summary>
    Blocked,

    /// <summary>Answered, but no usable product data this way.</summary>
    None,

    /// <summary>Not checked, e.g. no emails read from the store yet.</summary>
    NotTried,
}

public sealed record MethodCheck(ReadMethod Method, MethodResult Result, string Detail);

/// <summary>What a working method read, kept so it can be saved as a test sample.</summary>
public sealed record StoreSample(string? FeedJson, string? PageUrl, string? PageHtml, string? PageTitle, string? PageCurrency);

public sealed record StoreReading(string ShopKey, string ShopName, string Platform, IReadOnlyList<MethodCheck> Checks, StoreSample? Sample = null)
{
    /// <summary>The best method that works, or null when nothing reads this store yet.</summary>
    public MethodCheck? Best => Checks.Where(c => c.Result == MethodResult.Works).OrderBy(c => c.Method).FirstOrDefault();

    public MethodCheck Check(ReadMethod method) => Checks.First(c => c.Method == method);
}

/// <param name="Html">The page, when it was fetched (saved by the CLI for tuning).</param>
public sealed record PageReading(string? Html, ScrapedProduct? Product, string? Error);

/// <summary>
/// One place that answers "how can we read this store?": tries Shopify's products.json, then the Product data on a
/// product page, and looks at what the store's sale emails gave. It reads a handful of products only; the daily
/// crawl (<see cref="PriceCollectionService"/>) and the email import do the full work with the same parsers.
/// </summary>
public sealed class StoreReader
{
    private const int PagesToTry = 3;
    private static readonly TimeSpan EmailWindow = TimeSpan.FromDays(60);

    private readonly CatalogDbContext _db;
    private readonly PlatformDetector _detector;
    private readonly HttpPageFetcher _http;
    private readonly BrowserPageFetcher _browser;
    private readonly SitemapReader _sitemaps;
    private readonly IOptions<CatalogOptions> _options;
    private readonly TimeProvider _time;

    internal StoreReader(
        CatalogDbContext db,
        PlatformDetector detector,
        HttpPageFetcher http,
        BrowserPageFetcher browser,
        SitemapReader sitemaps,
        IOptions<CatalogOptions> options,
        TimeProvider time)
    {
        _db = db;
        _detector = detector;
        _http = http;
        _browser = browser;
        _sitemaps = sitemaps;
        _options = options;
        _time = time;
    }

    /// <summary>Checks all three methods for one store and saves the platform found on the shop row.</summary>
    /// <param name="useBrowser">Open product pages in the real Chrome (for stores that block plain HTTP).</param>
    public async Task<StoreReading> ReadAsync(Shop shop, bool useBrowser, CancellationToken cancellationToken)
    {
        if (shop.Dropped)
        {
            var dropped = new MethodCheck(ReadMethod.ShopifyJson, MethodResult.NotTried, "dropped as a place to buy");
            return new StoreReading(shop.Key, shop.Name, "-", [dropped, dropped with { Method = ReadMethod.JsonLd }, dropped with { Method = ReadMethod.Email }]);
        }

        var root = new Uri(new Uri(shop.BaseUrl).GetLeftPart(UriPartial.Authority));
        var platform = await DetectPlatformAsync(shop, root, cancellationToken);
        var (shopifyCheck, sampleUrl, feedJson) = await TryShopifyAsync(shop, root, platform.Platform, cancellationToken);
        var (pageCheck, pageProduct, pageHtml) = await TryProductPageAsync(shop, root, sampleUrl, platform.Platform == ShopPlatform.Shopify, useBrowser, cancellationToken);
        if (shopifyCheck.Result == MethodResult.Works && ShopifyCollector.CurrencyMismatch(pageProduct, shop.Currency) is { } mismatch)
        {
            shopifyCheck = shopifyCheck with { Result = MethodResult.None, Detail = mismatch };
        }

        if (pageCheck.Result != MethodResult.Works && !useBrowser && ResultOf(platform.Evidence) == MethodResult.Blocked)
        {
            // No page address to try (robots.txt and sitemap refused too): the home page already named the wall.
            pageCheck = pageCheck with { Result = MethodResult.Blocked, Detail = platform.Evidence };
        }

        var emailCheck = await EmailCheckAsync(shop, cancellationToken);
        var sample = new StoreSample(
            shopifyCheck.Result == MethodResult.Works ? feedJson : null,
            pageProduct?.Url,
            pageCheck.Result == MethodResult.Works ? pageHtml : null,
            pageProduct?.Title,
            pageProduct?.Offers.FirstOrDefault()?.Currency);
        return new StoreReading(shop.Key, shop.Name, platform.Platform.ToString(), [shopifyCheck, pageCheck, emailCheck], sample);
    }

    /// <summary>Reads one product page and shows what the parser finds: for tuning a new or failing store.</summary>
    public async Task<PageReading> ReadPageAsync(Uri url, bool useBrowser, string currency, CancellationToken cancellationToken, bool shopify = false)
    {
        string html;
        try
        {
            html = await Fetcher(useBrowser).GetPageAsync(shopify ? ShopifyMarket.Localized(url, currency) : url, cancellationToken);
        }
        catch (Exception ex) when (IsFetchFailure(ex) && !cancellationToken.IsCancellationRequested)
        {
            return new PageReading(null, null, ex.Message.FirstLine());
        }

        var product = JsonLdProductParser.Parse(html, url, currency);
        return new PageReading(html, product, product is { Offers.Count: > 0 } ? null : "no JSON-LD, microdata or price meta tags found");
    }

    private async Task<PlatformDetection> DetectPlatformAsync(Shop shop, Uri root, CancellationToken cancellationToken)
    {
        PlatformDetection detection;
        try
        {
            detection = await _detector.DetectAsync(root, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            detection = new PlatformDetection(ShopPlatform.Unknown, $"request failed: {ex.Message.FirstLine()}");
        }

        shop.Platform = detection.Platform;
        shop.PlatformEvidence = detection.Evidence.Truncate(200);
        shop.PlatformCheckedAt = _time.GetUtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        return detection;
    }

    private async Task<(MethodCheck Check, string? SampleUrl, string? Json)> TryShopifyAsync(Shop shop, Uri root, ShopPlatform platform, CancellationToken cancellationToken)
    {
        if (platform is not (ShopPlatform.Shopify or ShopPlatform.Unknown))
        {
            return (new MethodCheck(ReadMethod.ShopifyJson, MethodResult.None, $"not a Shopify store ({platform})"), null, null);
        }

        var feed = ShopifyMarket.Localized(new Uri(root, "/products.json?limit=5"), shop.Currency);
        try
        {
            var json = await _http.GetPageAsync(feed, cancellationToken);
            var products = ShopifyFeedParser.Parse(json, root, shop.Currency);
            if (products.Count == 0)
            {
                return (new MethodCheck(ReadMethod.ShopifyJson, MethodResult.None, "products.json is empty"), null, null);
            }

            return (new MethodCheck(ReadMethod.ShopifyJson, MethodResult.Works, $"products.json: {Describe(products[0])}"), products[0].Url, json);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or FormatException
                                   && !cancellationToken.IsCancellationRequested)
        {
            return (new MethodCheck(ReadMethod.ShopifyJson, ResultOf(ex), $"no feed: {ex.Message.FirstLine()}"), null, null);
        }
    }

    private async Task<(MethodCheck Check, ScrapedProduct? Product, string? Html)> TryProductPageAsync(Shop shop, Uri root, string? sampleUrl, bool shopify, bool useBrowser, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> urls;
        try
        {
            urls = await ProductUrlsAsync(shop, root, sampleUrl, useBrowser, cancellationToken);
        }
        catch (Exception ex) when (IsFetchFailure(ex) && !cancellationToken.IsCancellationRequested)
        {
            return (new MethodCheck(ReadMethod.JsonLd, ResultOf(ex), $"no product page found: {ex.Message.FirstLine()}"), null, null);
        }

        if (urls.Count == 0)
        {
            return (new MethodCheck(ReadMethod.JsonLd, MethodResult.NotTried,
                "no product page address: none in the sitemap, the database or the watch list (try: read <product url>)"), null, null);
        }

        var last = new MethodCheck(ReadMethod.JsonLd, MethodResult.None, "no product data on the page");
        foreach (var url in urls)
        {
            // A Shopify page asks for the store currency's country, as the feed does.
            var page = await ReadPageAsync(new Uri(url), useBrowser, shop.Currency, cancellationToken, shopify);
            if (page.Product is { Offers.Count: > 0 } priced && JsonLdCollector.OtherCurrency(priced, shop.Currency) is { } other)
            {
                // Kept as the product so a Shopify feed read in the store's currency is refused too.
                return (new MethodCheck(ReadMethod.JsonLd, MethodResult.None, $"page priced in {other}, the store is {shop.Currency}: {url}"), priced, null);
            }
            else if (page.Product is { Offers.Count: > 0 } product)
            {
                return (new MethodCheck(ReadMethod.JsonLd, MethodResult.Works, $"{(useBrowser ? "in Chrome" : "plain HTTP")}: {Describe(product)}"), product, page.Html);
            }

            last = page.Html is null ? new MethodCheck(ReadMethod.JsonLd, ResultOf(page.Error), page.Error ?? "request failed") : last;
            if (last.Result == MethodResult.Blocked)
            {
                break;
            }

            await Task.Delay(_options.Value.RequestDelayMs, cancellationToken);
        }

        return (last, null, null);
    }

    /// <summary>A few product pages to try: the Shopify sample, watched and recently priced products, then the sitemap.</summary>
    private async Task<IReadOnlyList<string>> ProductUrlsAsync(Shop shop, Uri root, string? sampleUrl, bool useBrowser, CancellationToken cancellationToken)
    {
        var urls = new List<string>();
        if (sampleUrl is not null)
        {
            urls.Add(sampleUrl);
        }

        urls.AddRange(await _db.WatchedProducts.Where(w => w.ShopId == shop.Id).OrderByDescending(w => w.AddedAt)
            .Select(w => w.Url).Take(PagesToTry).ToListAsync(cancellationToken));
        urls.AddRange(_options.Value.CoreProducts.Where(c => c.Shop == shop.Key).Select(c => c.Url));
        urls.AddRange(await _db.Products.Where(p => p.ShopId == shop.Id).OrderByDescending(p => p.LastSeenAt)
            .Select(p => p.Url).Take(PagesToTry).ToListAsync(cancellationToken));
        urls = urls.Distinct(StringComparer.OrdinalIgnoreCase).Take(PagesToTry).ToList();
        if (urls.Count > 0)
        {
            return urls;
        }

        var options = _options.Value.Shops.FirstOrDefault(s => s.Key == shop.Key);
        var pattern = string.IsNullOrWhiteSpace(options?.ProductUrlPattern)
            ? null
            : new Regex(options.ProductUrlPattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        if (pattern is not null && options!.ListingUrls.Count > 0)
        {
            var listed = await _sitemaps.GetListedProductUrlsAsync(Fetcher(useBrowser), root, options.ListingUrls, pattern, PagesToTry, cancellationToken);
            if (listed.Urls.Count > 0)
            {
                return listed.Urls;
            }
        }

        var sitemap = await _sitemaps.GetProductUrlsAsync(
            Fetcher(useBrowser), root, new Uri(shop.BaseUrl), options?.SitemapUrl, pattern, PagesToTry, cancellationToken);
        if (sitemap.Urls.Count == 0 && sitemap.LastError is { } error)
        {
            throw new HttpRequestException(error);
        }

        return sitemap.Urls.Take(PagesToTry).ToList();
    }

    private async Task<MethodCheck> EmailCheckAsync(Shop shop, CancellationToken cancellationToken)
    {
        var since = _time.GetUtcNow() - EmailWindow;
        var emails = await _db.NewsletterEmails
            .Where(e => e.ShopId == shop.Id && e.ReceivedAt >= since && e.Status != NewsletterStatus.Transactional)
            .Select(e => new { e.Status, e.PricesWritten })
            .ToListAsync(cancellationToken);
        if (emails.Count == 0)
        {
            var inbox = _options.Value.Shops.FirstOrDefault(s => s.Key == shop.Key)?.NewsletterInbox;
            return new MethodCheck(ReadMethod.Email, MethodResult.NotTried,
                inbox is null ? "not signed up to its newsletter" : $"no sale emails read in 60 days ({inbox} inbox; run: newsletters)");
        }

        var priced = emails.Count(e => e.Status == NewsletterStatus.Priced);
        var detail = $"{priced} of {emails.Count} emails in 60 days gave {emails.Sum(e => e.PricesWritten)} prices";
        return new MethodCheck(ReadMethod.Email, priced > 0 ? MethodResult.Works : MethodResult.None, detail);
    }

    private IPageFetcher Fetcher(bool useBrowser) => useBrowser ? _browser : _http;

    private static MethodResult ResultOf(Exception ex) =>
        ex is BlockedByBotWallException or GeoRedirectedException ? MethodResult.Blocked : ResultOf(ex.Message);

    /// <summary>Sitemap and page errors arrive as text; a bot wall or a country redirect names itself in it.</summary>
    private static MethodResult ResultOf(string? error) =>
        error is not null && (error.Contains("blocked by ", StringComparison.OrdinalIgnoreCase) || error.Contains("redirected", StringComparison.OrdinalIgnoreCase))
            ? MethodResult.Blocked
            : MethodResult.None;

    private static bool IsFetchFailure(Exception ex) =>
        ex is HttpRequestException or TaskCanceledException or TimeoutException or CollectorUnusableException
            or Microsoft.Playwright.PlaywrightException;

    private static string Describe(ScrapedProduct product)
    {
        var offer = product.Offers.MinBy(o => o.Price)!;
        var was = offer.ListPrice is { } listPrice && listPrice > offer.Price ? $" (was {listPrice:0.00})" : "";
        return $"\"{product.Title.Truncate(50)}\" {offer.Price:0.00} {offer.Currency}{was}, {product.Offers.Count} variants";
    }
}
