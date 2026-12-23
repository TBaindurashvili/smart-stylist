using System.Globalization;

namespace SmartStylist.Modules.Catalog.Reporting;

/// <summary>
/// The short words for a verdict that cards, the extension and Telegram show: a tag ("Buy now") and one line
/// ("Lowest price in 90 days"). The full reason stays in <see cref="DealAssessment.Reason"/>.
/// </summary>
public static class DealHeadline
{
    public static string Tag(DealVerdict verdict) => verdict switch
    {
        DealVerdict.BuyNow => "Buy now",
        DealVerdict.Wait => "Wait",
        DealVerdict.Unverified => "Checking again",
        DealVerdict.StillLearning => "Still learning",
        DealVerdict.FakeSale => "Not a real sale",
        _ => "Usual price",
    };

    public static string Line(DealAssessment a, decimal price, string currency)
    {
        string Money(decimal amount) => MoneyText.Short(amount, currency);
        return a.Verdict switch
        {
            DealVerdict.BuyNow when a.LowestBefore is { } low && price < low => $"Lowest price in {a.Days} days",
            DealVerdict.BuyNow when a.LowestBefore is { } low && price == low => $"Matches its lowest price in {a.Days} days",
            DealVerdict.BuyNow => "Rarely on sale, and below its usual price",
            DealVerdict.Unverified => "Looks like a real low; checking it again before we say so",
            DealVerdict.Wait when a.LowestBefore is { } low && a.LowestOn is { } on =>
                $"It was {Money(low)} on {on.ToString("MMM d", CultureInfo.InvariantCulture)}",
        DealVerdict.StillLearning => a.LowConfidence || a.UsualPrice is null
            ? $"Watching the price: day {a.Days} of {DealsReport.MinHistoryDays}"
            : "On sale since we started watching, so we don't know its normal price yet.",
            DealVerdict.FakeSale when a.UsualPrice is { } usual => $"It usually costs {Money(usual)}",
            _ => a.Reason,
        };
    }
}
