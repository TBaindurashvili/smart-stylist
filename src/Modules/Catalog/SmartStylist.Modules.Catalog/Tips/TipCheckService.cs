using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Domain;

namespace SmartStylist.Modules.Catalog.Tips;

/// <summary>What became of one lead. Read = its product page was read on the shop and went through the price checks.</summary>
public sealed record TipCheck(string PostId, string Brand, string? Shop, bool Read, string Outcome);

public sealed record TipRun(int PostsRead, IReadOnlyList<TipCheck> Leads);

/// <summary>
/// Turns Reddit posts into leads and checks each on the shop itself. A post is never a price: a linked product page on a
/// catalogue shop is read from the shop, saved through the usual sanity check, and from then on priced by every daily
/// crawl like any known product, so it can only become a deal after the twice-read and history rules. Brand-only posts
/// are reported; the brand's shops are read daily anyway.
/// </summary>
public sealed class TipCheckService
{
    private readonly IRedditClient _reddit;
    private readonly IPageFetcher _fetcher;
    private readonly PageCaptureService _capture;
    private readonly QualityCatalogue _catalogue;
    private readonly IOptions<CatalogOptions> _options;
    private readonly ILogger<TipCheckService> _logger;

    internal TipCheckService(IRedditClient reddit, HttpPageFetcher fetcher, PageCaptureService capture, QualityCatalogue catalogue,
        IOptions<CatalogOptions> options, ILogger<TipCheckService> logger)
    {
        _reddit = reddit;
        _fetcher = fetcher;
        _capture = capture;
        _catalogue = catalogue;
        _options = options;
        _logger = logger;
    }

    /// <summary>Throws when Reddit cannot be read, so the run fails and Temo hears about it.</summary>
    public async Task<TipRun> RunAsync(CancellationToken cancellationToken)
    {
        var posts = await _reddit.NewPostsAsync(cancellationToken);
        var shops = _options.Value.Shops;
        var leads = posts.Select(p => TipMatcher.Match(p, _catalogue, shops)).OfType<TipLead>().ToList();
        _logger.LogInformation("Tips: {Posts} posts, {Leads} about catalogue brands", posts.Count, leads.Count);

        var checks = new List<TipCheck>();
        var readPages = new HashSet<Uri>();
        foreach (var lead in leads)
        {
            var check = await CheckAsync(lead, readPages, cancellationToken);
            _logger.LogInformation("Tip {Post} ({Brand}): {Outcome}", check.PostId, check.Brand, check.Outcome);
            checks.Add(check);
        }

        return new TipRun(posts.Count, checks);
    }

    private async Task<TipCheck> CheckAsync(TipLead lead, HashSet<Uri> readPages, CancellationToken cancellationToken)
    {
        TipCheck Result(bool read, string outcome) => new(lead.PostId, lead.Brand.Name, lead.Shop?.Key, read, outcome);

        if (lead is not { Shop: { } shop, ProductPage: { } page })
        {
            return Result(false, "no product page of a catalogue shop linked; the brand's shops are read daily");
        }

        if (!shop.Enabled)
        {
            return Result(false, $"{shop.Name} is not read automatically ({shop.BlockedBy ?? "off"})");
        }

        if (shop.Strategy == CollectorStrategy.UniqloApi)
        {
            // Its pages show placeholder prices on sold-out items; the daily API read covers the whole store.
            return Result(false, $"{shop.Name} is read through its API daily, not from pages");
        }

        if (!readPages.Add(page))
        {
            return Result(true, "page already read in this run");
        }

        try
        {
            var html = await _fetcher.GetPageAsync(page, cancellationToken);
            var result = await _capture.CaptureAsync(new PageCapture(page.AbsoluteUri, html), PriceSource.Crawl, cancellationToken);
            await Task.Delay(_options.Value.RequestDelayMs, cancellationToken);
            return result.Status == PageCaptureStatus.Saved
                ? Result(true, $"read at {shop.Name}: {MoneyText.Format(result.Price!.Value, result.Currency!)}, {result.Headline}")
                : Result(false, $"read at {shop.Name}, no price kept ({result.Status})");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return Result(false, $"shop page not read: {ex.Message.FirstLine()}");
        }
    }
}
