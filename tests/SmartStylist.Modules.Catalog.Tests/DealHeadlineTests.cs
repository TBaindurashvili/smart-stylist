using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Catalog.Tests;

public class DealHeadlineTests
{
    private static readonly DateOnly Start = new(2026, 10, 1);

    private static List<PricePoint> Days(int count, decimal price, bool onSale = false) =>
        Enumerable.Range(0, count).Select(i => new PricePoint(Start.AddDays(i), price, onSale)).ToList();

    [Theory]
    [InlineData(75, "Lowest price in 21 days")]
    [InlineData(95, "Rarely on sale, and below its usual price")]
    [InlineData(80, "Matches its lowest price in 21 days")]
    public void Buy_now_says_how_low(decimal price, string expected)
    {
        var history = Days(20, 100m);
        history[5] = history[5] with { Price = 80m, OnSale = true };

        var a = DealsReport.Assess(history, price, null, "USD");

        Assert.Equal(expected, DealHeadline.Line(a, price, "USD"));
    }

    [Fact]
    public void Wait_names_the_lower_price_and_its_day()
    {
        var history = Enumerable.Range(0, 20).Select(i => new PricePoint(Start.AddDays(i), i % 2 == 0 ? 70m : 100m, i % 2 == 0)).ToList();

        var a = DealsReport.Assess(history, 80m, 100m, "USD");

        Assert.Equal(DealVerdict.Wait, a.Verdict);
        Assert.Equal("It was $70 on Oct 19", DealHeadline.Line(a, 80m, "USD"));
    }

    [Fact]
    public void Fake_sale_and_still_learning_read_plainly()
    {
        var fake = DealsReport.Assess(Days(20, 60m), 60m, 100m, "GBP");
        var learning = DealsReport.Assess(Days(3, 60m), 50m, 60m, "GBP");

        Assert.Equal("Not a real sale", DealHeadline.Tag(fake.Verdict));
        Assert.Equal("It usually costs £60", DealHeadline.Line(fake, 60m, "GBP"));
        Assert.Equal("Watching the price: day 4 of 14", DealHeadline.Line(learning, 50m, "GBP"));
    }

    [Fact]
    public void The_shops_was_price_is_never_struck_through_once_our_history_knows_the_usual_price()
    {
        // The item page once showed "was £225" when our own prices put the usual at £45.
        var a = DealsReport.Assess(Days(20, 45m), 45m, 225m, "GBP");

        Assert.Null(DealHeadline.StruckPrice(a, 45m));
        Assert.Null(DealHeadline.ShopClaim(a, 45m, 225m));
    }

    [Fact]
    public void A_real_low_strikes_through_our_own_usual_price_not_the_shops()
    {
        var a = DealsReport.Assess(Days(20, 100m), 75m, 225m, "USD");

        Assert.Equal(100m, DealHeadline.StruckPrice(a, 75m));
        Assert.Null(DealHeadline.ShopClaim(a, 75m, 225m));
    }

    [Fact]
    public void While_still_learning_the_shops_was_price_is_only_the_shops_claim()
    {
        var a = DealsReport.Assess(Days(3, 60m), 50m, 60m, "GBP");

        Assert.Null(DealHeadline.StruckPrice(a, 50m));
        Assert.Equal(60m, DealHeadline.ShopClaim(a, 50m, 60m));
    }

    [Theory]
    [InlineData(78, "USD", "$78")]
    [InlineData(29.9, "USD", "$29.90")]
    [InlineData(1250, "GBP", "£1,250")]
    [InlineData(120, "GEL", "120 GEL")]
    public void Short_money(decimal amount, string currency, string expected) =>
        Assert.Equal(expected, MoneyText.Short(amount, currency));
}
