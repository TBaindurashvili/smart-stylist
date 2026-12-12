using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog.Domain;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>
/// Reads Shopify's public /products.json feed: every product and size with price and "compare at" price. The feed
/// states no currency, so the first product's own page is read once per run: when its Product data names another
/// currency than the shop's (Shopify Markets prices by visitor country), the feed is refused rather than mislabelled.
/// Both requests ask for the store currency's country (<see cref="ShopifyMarket"/>), so a run from Georgia reads USD too.
/// </summary>
internal sealed class ShopifyCollector(HttpPageFetcher fetcher, IOptions<CatalogOptions> options, ILogger<ShopifyCollector> logger) : IShopCollector
{
    private const int PageSize = 250;

    public CollectorStrategy Strategy => CollectorStrategy.Shopify;

    public async Task<CollectorResult> CollectAsync(ShopRequest request, CancellationToken cancellationToken)
    {
        var products = new List<ScrapedProduct>();
        for (var page = 1; products.Count < request.MaxProducts; page++)
        {
            var url = ShopifyMarket.Localized(new Uri(request.ShopRoot, $"/products.json?limit={PageSize}&page={page}"), request.Currency);
            IReadOnlyList<ScrapedProduct> batch;
            try
            {
                var json = await fetcher.GetPageAsync(url, cancellationToken);
                batch = ShopifyFeedParser.Parse(json, request.ShopRoot, request.Currency);
            }
            catch (Exception ex) when (page == 1 && ex is HttpRequestException or JsonException or FormatException)
            {
                throw new CollectorUnusableException($"Shopify: no feed at {url} ({ex.Message.FirstLine()})", ex);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or FormatException or TaskCanceledException
                                       && !cancellationToken.IsCancellationRequested)
            {
                // A later page failing keeps what was read; the run counts the failure instead of losing every page.
                logger.LogWarning("Shopify page {Page} of {Shop} failed: {Error}", page, request.ShopRoot.Host, ex.Message.FirstLine());
                return new CollectorResult(products.Take(request.MaxProducts).ToList(), FailedRequests: 1);
            }

            if (batch.Count == 0)
            {
                break;
            }

            if (page == 1 && await CurrencyMismatchAsync(batch[0].Url, request.Currency, cancellationToken) is { } mismatch)
            {
                throw new CollectorUnusableException($"Shopify: {mismatch}");
            }

            products.AddRange(batch);
            await Task.Delay(options.Value.RequestDelayMs, cancellationToken);
        }

        return new CollectorResult(products.Take(request.MaxProducts).ToList(), FailedRequests: 0);
    }

    /// <summary>Why the feed's currency cannot be trusted, or null when the product page agrees (or names none).</summary>
    private async Task<string?> CurrencyMismatchAsync(string productUrl, string currency, CancellationToken cancellationToken)
    {
        try
        {
            var url = new Uri(productUrl);
            var page = JsonLdProductParser.Parse(await fetcher.GetPageAsync(ShopifyMarket.Localized(url, currency), cancellationToken), url, currency);
            return CurrencyMismatch(page, currency);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Could not check the currency on {Url}: {Error}", productUrl, ex.Message.FirstLine());
            return null;
        }
    }

    internal static string? CurrencyMismatch(ScrapedProduct? page, string currency) =>
        page?.Offers.Select(o => o.Currency).FirstOrDefault(c => !string.Equals(c, currency, StringComparison.OrdinalIgnoreCase)) is { } other
            ? $"currency mismatch: the feed is read as {currency}, but the product page says {other}"
            : null;
}
