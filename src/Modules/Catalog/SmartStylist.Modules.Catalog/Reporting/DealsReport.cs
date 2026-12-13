using System.Globalization;
using Microsoft.EntityFrameworkCore;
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
    string? Colour = null);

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

public sealed class DealsReport(CatalogDbContext db, TimeProvider time, DealsCache? cache = null)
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
            return Result(DealVerdict.FakeSale,
                $"Skip: the crossed-out price is not real, it usually costs {Money(usual)}.");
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
    public Task<IReadOnlyList<DealRow>> BuildAsync(CancellationToken cancellationToken) =>
        cache is null ? BuildAsync(null, cancellationToken) : cache.GetOrBuild(() => BuildAsync(null, CancellationToken.None));

    /// <summary>One product's row, or null when it has no deal: reads only that product's prices.</summary>
    public async Task<DealRow?> ForProductAsync(long productId, CancellationToken cancellationToken) =>
        (await BuildAsync(productId, cancellationToken)).FirstOrDefault();

    private async Task<IReadOnlyList<DealRow>> BuildAsync(long? productId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var recentFrom = today.AddDays(-RecentDays);
        var historyFrom = today.AddDays(-HistoryDays);

        var products = await db.Products.AsNoTracking()
            .Where(p => productId == null || p.Id == productId)
            .Where(p => !p.Shop.Dropped && p.Snapshots.Any(s => s.ObservedOn >= recentFrom))
            .Select(p => new
            {
                p.Id, ShopName = p.Shop.Name, p.Title, p.Brand, p.Url, p.ImageUrl,
                Snapshots = p.Snapshots
                    .Where(s => s.ObservedOn >= historyFrom)
                    .Select(s => new { s.VariantKey, s.SizeLabel, s.Colour, s.ObservedOn, s.Price, s.ListPrice, s.Currency, s.Source, s.SeenCount })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var rows = new List<DealRow>();
        foreach (var p in products.Where(p => !AdultClothing.IsNot(p.Title, p.Url)))
        {
            DealRow? best = null;
            foreach (var variant in p.Snapshots.GroupBy(s => (s.VariantKey, s.Currency)))
            {
                var series = variant.OrderBy(s => s.ObservedOn).ToList();
                var latest = series[^1];
                if (latest.ObservedOn < recentFrom)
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

                var row = new DealRow(p.Id, p.ShopName, p.Title, p.Brand, p.Url, p.ImageUrl, latest.Currency, latest.Price,
                    latest.ListPrice, latest.ObservedOn, latest.Source, assessment, latest.VariantKey, latest.SizeLabel, latest.Colour);
                if (best is null || Better(row, best))
                {
                    best = row;
                }
            }

            if (best is not null)
            {
                rows.Add(best);
            }
        }

        return rows
            .OrderBy(r => r.Assessment.Verdict)
            .ThenByDescending(r => r.Assessment.RealDiscount ?? r.Assessment.ClaimedDiscount ?? 0)
            .ToList();
    }

    private static bool Better(DealRow a, DealRow b) =>
        a.Assessment.Verdict != b.Assessment.Verdict
            ? a.Assessment.Verdict < b.Assessment.Verdict
            : (a.Assessment.RealDiscount ?? a.Assessment.ClaimedDiscount ?? 0) > (b.Assessment.RealDiscount ?? b.Assessment.ClaimedDiscount ?? 0);
}
