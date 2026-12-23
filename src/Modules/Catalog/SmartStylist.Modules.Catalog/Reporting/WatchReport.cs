using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Reporting;

/// <summary>
/// What Wearworth is doing right now, in numbers a shopper can read. It explains an empty Today or Deals page:
/// how many shops and items are watched, whether prices were read today, and when the first verdicts can come.
/// </summary>
/// <param name="ShopsWithPrices">Shops that gave at least one price in the last <see cref="WatchReport.ShopDays"/> days.</param>
/// <param name="ShopsSetUp">Shops switched on for reading.</param>
/// <param name="ItemsWatched">Items with a price in the last <see cref="DealsReport.RecentDays"/> days.</param>
/// <param name="PricesToday">Prices (one per size and colour) read today.</param>
/// <param name="LastReadOn">The last day any price was read; null when none ever was.</param>
/// <param name="DaysOfPrices">Days on which any price was read.</param>
public sealed record WatchStatus(int ShopsWithPrices, int ShopsSetUp, int ItemsWatched, int PricesToday, DateOnly? LastReadOn, int DaysOfPrices)
{
    /// <summary>Days of daily reads still needed before the oldest items can get a verdict; 0 when they already can.</summary>
    public int DaysUntilVerdicts => Math.Max(0, DealsReport.MinHistoryDays + 1 - DaysOfPrices);

    /// <summary>One or two plain sentences on what is happening and what comes next.</summary>
    public string Summary(DateOnly today)
    {
        if (LastReadOn is not { } last)
        {
            return "No prices have been read yet. Once the daily price read runs, items show up here, and each item gets a verdict once we have enough of its own prices.";
        }

        if (last < today)
        {
            return $"Prices were last read on {Day(last)}. Nothing new arrives until the daily price read runs again.";
        }

        return DaysUntilVerdicts == 0
            ? "Items with enough of their own prices are judged again each morning. Items on sale since we started watching may stay unjudged."
            : $"{Plural(DaysOfPrices, "day")} of prices so far. An item needs about two weeks of its own prices before we judge it. Items on sale since we started watching may never get a verdict.";
    }

    public static string Day(DateOnly day) => day.ToString("d MMMM", CultureInfo.InvariantCulture);

    public static string Plural(int count, string noun) => $"{count:#,0} {noun}{(count == 1 ? "" : "s")}";
}

public sealed class WatchReport(CatalogDbContext db, TimeProvider time)
{
    /// <summary>A shop counts as giving prices when it gave one this recently.</summary>
    public const int ShopDays = 7;

    public async Task<WatchStatus> BuildAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var shopsFrom = today.AddDays(-ShopDays);
        var itemsFrom = today.AddDays(-DealsReport.RecentDays);
        var prices = db.PriceSnapshots.AsNoTracking().Where(s => !s.Product.Shop.Dropped);

        var shopsWithPrices = await prices.Where(s => s.ObservedOn >= shopsFrom).Select(s => s.Product.ShopId).Distinct().CountAsync(cancellationToken);
        var shopsSetUp = await db.Shops.AsNoTracking().CountAsync(s => s.Enabled && !s.Dropped, cancellationToken);
        var items = await prices.Where(s => s.ObservedOn >= itemsFrom).Select(s => s.ProductId).Distinct().CountAsync(cancellationToken);
        var pricesToday = await prices.CountAsync(s => s.ObservedOn == today, cancellationToken);
        var days = await prices.Select(s => s.ObservedOn).Distinct().OrderByDescending(d => d).ToListAsync(cancellationToken);

        return new WatchStatus(shopsWithPrices, shopsSetUp, items, pricesToday, days.Count == 0 ? null : days[0], days.Count);
    }
}
