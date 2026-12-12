using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Tests;

public class PickMessageTests
{
    private static Pick Pick(string title = "Jacket", string? pricedSize = "M", string? mySize = "M") => new(
        new DealRow(1, "Taylor Stitch", title, "Taylor Stitch", "https://taylorstitch.com/p/1", null, "USD", 98m, 148m,
            new DateOnly(2026, 12, 11), PriceSource.Crawl,
            new DealAssessment(DealVerdict.BuyNow, "Buy now: never been this cheap.", 0.3m, 0.3m, 140m, 100m, new DateOnly(2026, 11, 1), 30, false),
            SizeLabel: pricedSize),
        "Taylor Stitch", new StyleMatch(3, false, "A brand they love."),
        new SizeAdvice(mySize, FitConfidence.High, "fitted perfectly.", []),
        new PickJudgement(10, true, null));

    [Fact]
    public void Caption_is_the_verdict_name_price_one_reason_and_size()
    {
        var caption = PickMessage.Caption(Pick());

        Assert.Equal("""
            <b>Buy now</b> · Taylor Stitch Jacket
            <b>$98</b>, usually $140
            Lowest price in 30 days.
            Your size: M.
            """.ReplaceLineEndings("\n"), caption);
    }

    [Fact]
    public void Says_so_when_the_price_is_for_another_size()
    {
        Assert.EndsWith("Your size: L. This price is for size S, so check yours.", PickMessage.Caption(Pick(pricedSize: "S", mySize: "L")));
        Assert.EndsWith("We don't know your size in this brand yet.", PickMessage.Caption(Pick(mySize: null)));
    }

    [Fact]
    public void Brand_is_not_repeated_and_html_is_escaped()
    {
        var caption = PickMessage.Caption(Pick(title: "Taylor Stitch <Ojai> jacket"));

        Assert.Contains("· Taylor Stitch &lt;Ojai&gt; jacket", caption);
    }

    [Fact]
    public void Intro_counts_and_caps_the_day()
    {
        Assert.Equal("Good morning Temo. 1 thing is worth buying today.", PickMessage.Intro("Temo", 1));
        Assert.EndsWith($"Here are the best {PickMessage.MaxPerDay}; the rest are on the website.", PickMessage.Intro("Temo", 7));
    }
}
