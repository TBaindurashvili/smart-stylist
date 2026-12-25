using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Reporting;

public enum DealVerdict
{
    /// <summary>Never been this cheap, or a rare sale on an item that is usually full price.</summary>
    BuyNow,

    /// <summary>Below the usual price, but it has been cheaper before.</summary>
    Wait,

    /// <summary>Would be "buy now", but the price was read only once so far. Never told until a second read agrees.</summary>
    Unverified,

    /// <summary>Not enough price history yet to judge the discount.</summary>
    StillLearning,

    /// <summary>The shop shows a "was" price, but this is about what it usually costs.</summary>
    FakeSale,

    /// <summary>Not on sale and not below the usual price. Left off the deals page.</summary>
    UsualPrice,
}

/// <summary>One earlier day of a product: its lowest price that day and whether the shop showed a "was" price.</summary>
/// <param name="Outside">Outside evidence (an archived page or a written-down price), not a price the app saw itself.</param>
/// <param name="Confidence">How much the day's source is trusted (<see cref="PriceSourceExtensions.Confidence"/>).</param>
public sealed record PricePoint(DateOnly Day, decimal Price, bool OnSale, bool Outside = false, decimal Confidence = 1m);

/// <summary>A price judged against the product's own history.</summary>
/// <param name="ClaimedDiscount">What the shop's crossed-out price says, 0.3 = 30% off.</param>
/// <param name="RealDiscount">Below the usual (median) price of earlier days; null while there is too little history.</param>
/// <param name="Reason">One line: buy now or wait, and why.</param>
/// <param name="LowConfidence">The verdict leans on outside evidence because the app has under two weeks of its own prices.</param>
public sealed record DealAssessment(
    DealVerdict Verdict,
    string Reason,
    decimal? ClaimedDiscount,
    decimal? RealDiscount,
    decimal? UsualPrice,
    decimal? LowestBefore,
    DateOnly? LowestOn,
    int Days,
    bool LowConfidence = false);

/// <summary>One variant (size and colour) of a product, judged on that variant's own price history.</summary>
public sealed record DealRow(
    long ProductId,
    string ShopName,
    string Title,
    string? Brand,
    string Url,
    string? ImageUrl,
    string Currency,
    decimal Price,
    decimal? ListPrice,
    DateOnly ObservedOn,
    PriceSource Source,
    DealAssessment Assessment,
    string VariantKey = "",
    string? SizeLabel = null,
    string? Colour = null,
    bool? InStock = null,
    string? ProductType = null);

/// <summary>
/// The deals worth a look, judged by Temo's price rule instead of a percentage:
/// "When something usually isn't on sale and has never been cheaper, select it."
/// Buy now when the price is the lowest seen, or when an item that is rarely discounted is below its usual price.
/// Wait when it has been cheaper before. "Usual" is the median of the daily lowest price on earlier days.
/// </summary>
/// <summary>
/// The web pages' shared deals for a few minutes. Prices arrive twice a day and judging every product reads every
/// price of the last year, so pages share one result instead of each reading it again. Registered by the web host
/// only: the worker writes prices and must always judge the newest ones.
/// </summary>
public sealed class DealsCache(TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly Lock _gate = new();
    private (DateTimeOffset At, Task<IReadOnlyList<DealRow>> Rows)? _last;

    public Task<IReadOnlyList<DealRow>> GetOrBuild(Func<Task<IReadOnlyList<DealRow>>> build)
    {
        lock (_gate)
        {
            var now = time.GetUtcNow();
            if (_last is { } last && now - last.At < Lifetime && !last.Rows.IsFaulted && !last.Rows.IsCanceled)
            {
                return last.Rows;
            }

            var rows = build();
            _last = (now, rows);
            return rows;
        }
    }
}

public sealed class DealsReport(CatalogDbContext db, TimeProvider time, DealsCache? cache = null, IServiceScopeFactory? scopes = null)
{

    /// <summary>Days of earlier prices needed before a verdict, about two weeks of daily prices.</summary>
    public const int MinHistoryDays = 14;

    /// <summary>
    /// Outside evidence is enough for a first, less certain verdict when it gives at least this many earlier days
    /// spread over at least <see cref="MinOutsideSpanDays"/> days. Days are weighted by their source's confidence,
    /// so written-down prices need more days than archived pages: 3 archived days, or 5 days of notes.
    /// </summary>
    public const int MinOutsideDays = 3;

    private static readonly decimal MinOutsideWeight = MinOutsideDays * PriceSource.Archive.Confidence();

    public const int MinOutsideSpanDays = 21;

    /// <summary>An item on sale on fewer than this share of earlier days is "usually not on sale".</summary>
    public const decimal RarelyOnSaleShare = 0.2m;

    /// <summary>Own days on sale at one price before the crossed-out price counts as fake.</summary>
    public const int MinFakeSaleDays = 60;

    /// <summary>Only prices seen this recently are shown; older ones may have ended.</summary>
    public const int RecentDays = 14;

    private const int HistoryDays = 365;

    public static DealAssessment Assess(IReadOnlyList<PricePoint> earlier, decimal price, decimal? listPrice, string currency = "")
    {
        decimal? claimed = listPrice > price ? Math.Round((listPrice.Value - price) / listPrice.Value, 4) : null;
        var days = earlier.Count + 1;
        var ownDays = earlier.Count(p => !p.Outside);
        var outsideDays = earlier.Count - ownDays;
        var span = earlier.Count == 0 ? 0 : earlier.Max(p => p.Day).DayNumber - earlier.Min(p => p.Day).DayNumber;
        var outsideWeight = earlier.Where(p => p.Outside).Sum(p => p.Confidence);
        var lowConfidence = ownDays < MinHistoryDays;
        if (lowConfidence && (outsideDays == 0 || earlier.Count < MinOutsideDays || span < MinOutsideSpanDays || ownDays + outsideWeight < MinOutsideWeight))
        {
            return new DealAssessment(DealVerdict.StillLearning,
                $"Only {days} day(s) of prices so far, so it's too early to say whether this sale is real.",
                claimed, null, null, null, null, days);
        }

        var usual = earlier.Select(p => p.Price).Median()!.Value;
        var lowestPoint = earlier.OrderBy(p => p.Price).ThenByDescending(p => p.Day).First();
        var lowest = lowestPoint.Price;
        var real = usual <= 0 ? 0 : Math.Round((usual - price) / usual, 4);
        var saleDays = earlier.Count(p => p.OnSale || p.Price < usual);
        var rarelyOnSale = (decimal)saleDays / earlier.Count < RarelyOnSaleShare;

        string Money(decimal amount) => MoneyText.Format(amount, currency);
        string Day(DateOnly day) => day.ToString("MMM d", CultureInfo.InvariantCulture);

        DealAssessment Result(DealVerdict verdict, string reason) =>
            new(verdict, lowConfidence ? $"{reason} Less certain: {outsideDays} of {earlier.Count} earlier days are outside evidence (archived pages or notes)." : reason,
                claimed, real, usual, lowest, lowestPoint.Day, days, lowConfidence);

        if (price < usual && price <= lowest)
        {
            return Result(DealVerdict.BuyNow, price < lowest
                ? $"Buy now: never been this cheap in {days} days (lowest before {Money(lowest)}, usually {Money(usual)})."
                : $"Buy now: matches its lowest price in {days} days (usually {Money(usual)}).");
        }

        if (price < usual && rarelyOnSale)
        {
            return Result(DealVerdict.BuyNow,
                $"Buy now: rarely discounted (on sale {saleDays} of {earlier.Count} days) and below its usual {Money(usual)}. It was {Money(lowest)} on {Day(lowestPoint.Day)}.");
        }

        if (price < usual)
        {
            return Result(DealVerdict.Wait,
                $"Wait: it was {Money(lowest)} on {Day(lowestPoint.Day)}, so a lower price is likely to come back.");
        }

        if (claimed is not null)
        {
            // Only our own history can prove a "was" price is fake: a seen price at or below this one with no sale
            // mark, or 60 own days on sale at this price (so the crossed-out price was never the normal one).
            var seenAtOrBelowUnsold = earlier.Any(p => !p.Outside && !p.OnSale && p.Price <= price);
            var onSaleAtThisPriceDays = earlier.Count(p => !p.Outside && p.OnSale && p.Price == price);
            if (seenAtOrBelowUnsold || onSaleAtThisPriceDays >= MinFakeSaleDays)
            {
                return Result(DealVerdict.FakeSale,
                    $"Skip: the crossed-out price is not real, it usually costs {Money(usual)}.");
            }

            return Result(DealVerdict.StillLearning,
                "On sale since we started watching, so we don't know its normal price yet.");
        }

        return Result(DealVerdict.UsualPrice, $"Its usual price ({Money(usual)}).");
    }

    /// <summary>
    /// The rule "a price counts only once it was seen twice": two reads on the same day (<see cref="PriceSnapshot.SeenCount"/>)
    /// or the same price the day before. A "buy now" read once becomes <see cref="DealVerdict.Unverified"/>.
    /// </summary>
    public static DealAssessment RequireSecondRead(DealAssessment assessment, bool seenTwice) =>
        assessment.Verdict == DealVerdict.BuyNow && !seenTwice
            ? assessment with { Verdict = DealVerdict.Unverified, Reason = $"Seen once so far; waiting for a second read before calling it a deal. {assessment.Reason}" }
            : assessment;

    /// <summary>
    /// Every product's best variant: each size and colour is judged on its own history (a sold-out size or another
    /// colour never makes a fake low), and the product's row is the variant with the best verdict.
    /// </summary>
    public async Task<IReadOnlyList<DealRow>> BuildAsync(CancellationToken cancellationToken) =>
        BestPerProduct(await VariantsAsync(cancellationToken));

    /// <summary>
    /// Every judged variant that is not known to be sold out, for all products. Shared by everyone (no personal data),
    /// so a person's size can be chosen from it with <see cref="SizedDeals"/>.
    /// </summary>
    public Task<IReadOnlyList<DealRow>> VariantsAsync(CancellationToken cancellationToken) =>
        cache is null || scopes is null ? JudgeVariantsAsync(null, cancellationToken) : cache.GetOrBuild(SharedVariantsAsync);

    /// <summary>
    /// The shared result outlives the request that asked first, so it is read with a database context of its own.
    /// With the request's context, a page that ended early disposed it and the next page failed (ObjectDisposedException).
    /// </summary>
    private async Task<IReadOnlyList<DealRow>> SharedVariantsAsync()
    {
        await using var scope = scopes!.CreateAsyncScope();
        var own = new DealsReport(scope.ServiceProvider.GetRequiredService<CatalogDbContext>(), time);
        return await own.JudgeVariantsAsync(null, CancellationToken.None);
    }

    /// <summary>One product's row, or null when it has no deal: reads only that product's prices.</summary>
    public async Task<DealRow?> ForProductAsync(long productId, CancellationToken cancellationToken) =>
        BestPerProduct(await ProductVariantsAsync(productId, cancellationToken)).FirstOrDefault();

    /// <summary>Every size of one product, each judged on its own history: what a person's size is picked from.</summary>
    public Task<IReadOnlyList<DealRow>> ProductVariantsAsync(long productId, CancellationToken cancellationToken) =>
        JudgeVariantsAsync(productId, cancellationToken);

    /// <summary>The variant with the best verdict for each product, best deals first.</summary>
    public static IReadOnlyList<DealRow> BestPerProduct(IEnumerable<DealRow> variants) => variants
        .GroupBy(v => v.ProductId)
        .Select(g => g.Aggregate((best, row) => Better(row, best) ? row : best))
        .OrderBy(r => r.Assessment.Verdict)
        .ThenByDescending(r => r.Assessment.RealDiscount ?? r.Assessment.ClaimedDiscount ?? 0)
        .ToList();

    private async Task<IReadOnlyList<DealRow>> JudgeVariantsAsync(long? productId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var recentFrom = today.AddDays(-RecentDays);
        var historyFrom = today.AddDays(-HistoryDays);

        var products = await db.Products.AsNoTracking()
            .Where(p => productId == null || p.Id == productId)
            .Where(p => !p.Shop.Dropped && p.Snapshots.Any(s => s.ObservedOn >= recentFrom))
            .Select(p => new
            {
                p.Id, ShopName = p.Shop.Name, p.Title, p.Brand, p.ProductType, p.Url, p.ImageUrl,
                Snapshots = p.Snapshots
                    .Where(s => s.ObservedOn >= historyFrom)
                    .Select(s => new { s.VariantKey, s.SizeLabel, s.Colour, s.ObservedOn, s.Price, s.ListPrice, s.Currency, s.Source, s.SeenCount, s.InStock })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var rows = new List<DealRow>();
        foreach (var p in products.Where(p => !AdultClothing.IsNot(p.Title, p.Url)))
        {
            var shopLatestRead = p.Snapshots.Max(s => s.ObservedOn);
            foreach (var variant in p.Snapshots.GroupBy(s => (s.VariantKey, s.Currency)))
            {
                var series = variant.OrderBy(s => s.ObservedOn).ToList();
                var latest = series[^1];
                // Missing from the shop's latest read counts as sold out; a sold-out size is never offered.
                if (latest.ObservedOn < recentFrom || latest.ObservedOn < shopLatestRead || latest.InStock == false)
                {
                    continue;
                }

                var earlier = series.Take(series.Count - 1)
                    .Select(s => new PricePoint(s.ObservedOn, s.Price, s.ListPrice > s.Price, s.Source.IsOutsideEvidence(), s.Source.Confidence()))
                    .ToList();
                var dayBefore = series.Count > 1 ? series[^2] : null;
                var seenTwice = latest.SeenCount >= 2
                    || (dayBefore is not null && dayBefore.ObservedOn == latest.ObservedOn.AddDays(-1) && dayBefore.Price == latest.Price
                        && !dayBefore.Source.IsOutsideEvidence());
                var assessment = RequireSecondRead(Assess(earlier, latest.Price, latest.ListPrice, latest.Currency), seenTwice);
                if (assessment.Verdict == DealVerdict.UsualPrice
                    || (assessment.Verdict == DealVerdict.StillLearning && assessment.ClaimedDiscount is null))
                {
                    continue;
                }

                rows.Add(new DealRow(p.Id, p.ShopName, p.Title, p.Brand, p.Url, p.ImageUrl, latest.Currency, latest.Price,
                    latest.ListPrice, latest.ObservedOn, latest.Source, assessment, latest.VariantKey, latest.SizeLabel, latest.Colour, latest.InStock,
                    p.ProductType));
            }
        }

        return rows;
    }

    /// <summary>Whether <paramref name="a"/> is a better deal than <paramref name="b"/>: the verdict first, then the saving.</summary>
    public static bool Better(DealRow a, DealRow b) =>
        a.Assessment.Verdict != b.Assessment.Verdict
            ? a.Assessment.Verdict < b.Assessment.Verdict
            : (a.Assessment.RealDiscount ?? a.Assessment.ClaimedDiscount ?? 0) > (b.Assessment.RealDiscount ?? b.Assessment.ClaimedDiscount ?? 0);
}
