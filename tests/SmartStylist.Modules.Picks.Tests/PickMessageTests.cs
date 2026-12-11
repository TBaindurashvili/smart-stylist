using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Tests;

public class PickMessageTests
{
    private static Pick Pick(int n, string reason) => new(
        new DealRow(n, "Taylor Stitch", $"Jacket {n}", "Taylor Stitch", $"https://taylorstitch.com/p/{n}", null, "USD", 98m, 148m,
            new DateOnly(2026, 12, 11), PriceSource.Crawl,
            new DealAssessment(DealVerdict.BuyNow, reason, 0.3m, 0.2m, 140m, 100m, new DateOnly(2026, 11, 1), 30, false)),
        "Taylor Stitch", new StyleMatch(3, false, "A brand they love."), new SizeAdvice("M", FitConfidence.High, "M: fitted perfectly.", []),
        new PickJudgement(10, true, null));

    [Fact]
    public void Does_not_promise_the_price_is_in_their_size()
    {
        var text = PickMessage.Telegram("Temo", [Pick(1, "Lowest in 30 days.")]);

        Assert.DoesNotContain("in your size", text);
        Assert.Contains("check yours", text);
    }

    [Fact]
    public void A_long_message_stops_under_telegrams_limit_and_counts_the_rest()
    {
        var picks = Enumerable.Range(1, 8).Select(n => Pick(n, new string('x', 900))).ToList();

        var text = PickMessage.Telegram("Temo", picks);

        Assert.True(text.Length < 4_096, $"{text.Length} characters");
        Assert.Matches(@"…and \d more on the Picks page", text);
    }
}
