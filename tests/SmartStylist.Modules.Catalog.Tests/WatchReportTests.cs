using Microsoft.Extensions.DependencyInjection;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Catalog.Tests;

public class WatchReportTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private static readonly ShopOptions Levis = new() { Key = "levis", Name = "Levi's", BaseUrl = "https://www.levi.com/US/en_US", Currency = "USD" };

    [Fact]
    public async Task Counts_shops_items_and_todays_prices()
    {
        await using var host = new TestHost(Levis);
        await host.InitializeAsync();
        await CaptureAsync(host, 100m);
        host.Time.Advance(TimeSpan.FromDays(1));
        await CaptureAsync(host, 90m);

        var status = await host.InScopeAsync(sp => sp.GetRequiredService<WatchReport>().BuildAsync(CancellationToken.None));

        Assert.Equal(1, status.ShopsWithPrices);
        Assert.Equal(1, status.ShopsSetUp);
        Assert.Equal(1, status.ItemsWatched);
        Assert.Equal(2, status.PricesToday); // sizes M and L
        Assert.Equal(DateOnly.FromDateTime(host.Time.GetUtcNow().UtcDateTime), status.LastReadOn);
        Assert.Equal(2, status.DaysOfPrices);
        Assert.Equal(13, status.DaysUntilVerdicts);
    }

    [Fact]
    public void Nothing_read_yet_says_so()
    {
        var status = new WatchStatus(0, 11, 0, 0, null, 0);

        Assert.StartsWith("No prices have been read yet.", status.Summary(Today));
    }

    [Fact]
    public void A_stale_read_names_the_last_day()
    {
        var status = new WatchStatus(5, 11, 300, 0, Today.AddDays(-1), 2);

        Assert.Equal("Prices were last read on 12 December. Nothing new arrives until the daily price read runs again.", status.Summary(Today));
    }

    [Fact]
    public void Early_days_say_prices_so_far_without_promising_a_date()
    {
        var status = new WatchStatus(5, 11, 300, 900, Today, 3);

        Assert.Equal(12, status.DaysUntilVerdicts);
        Assert.Contains("3 days of prices so far", status.Summary(Today));
        Assert.DoesNotContain("around", status.Summary(Today));
        Assert.Contains("may never get a verdict", status.Summary(Today));
    }

    [Fact]
    public void Two_weeks_of_prices_means_items_with_enough_history_are_judged()
    {
        var status = new WatchStatus(5, 11, 300, 900, Today, 15);

        Assert.Equal(0, status.DaysUntilVerdicts);
        Assert.StartsWith("Items with enough of their own prices", status.Summary(Today));
    }

    private static Task<PageCaptureResult> CaptureAsync(TestHost host, decimal price) =>
        host.InScopeAsync(sp => sp.GetRequiredService<PageCaptureService>().CaptureAsync(new PageCapture("https://www.levi.com/US/en_US/jeans/p/045415", $$"""
            <script type="application/ld+json">
            {"@type":"Product","sku":"045415","name":"541 Jeans","offers":[
              {"@type":"Offer","sku":"045415-M","itemOffered":{"size":"M"},"price":"{{price}}","priceCurrency":"USD","availability":"https://schema.org/InStock"},
              {"@type":"Offer","sku":"045415-L","itemOffered":{"size":"L"},"price":"100","priceCurrency":"USD","availability":"https://schema.org/InStock"}]}
            </script>
            """), CancellationToken.None));
}

public class BrandPicturesTests
{
    [Fact]
    public async Task A_brand_gets_the_photo_of_its_latest_product_from_its_own_store()
    {
        var levis = new ShopOptions { Key = "levis", Name = "Levi's", BaseUrl = "https://www.levi.com/US/en_US", Currency = "USD" };
        var brand = new BrandOptions { Key = "levis", Name = "Levi's", Shops = ["levis"] };
        await using var host = new TestHost([brand], levis);
        await host.InitializeAsync();
        await host.InScopeAsync(sp => sp.GetRequiredService<PageCaptureService>().CaptureAsync(new PageCapture("https://www.levi.com/US/en_US/jeans/p/045415", """
            <script type="application/ld+json">
            {"@type":"Product","sku":"045415","name":"541 Athletic Taper Jeans","image":"https://lsco.scene7.com/045415.jpg",
             "offers":{"@type":"Offer","price":"98","priceCurrency":"USD"}}
            </script>
            """), CancellationToken.None));

        var pictures = await host.InScopeAsync(sp => sp.GetRequiredService<Catalogue.BrandPictures>().LatestAsync(CancellationToken.None));

        var picture = Assert.Single(pictures).Value;
        Assert.Equal("Levi's", picture.Brand);
        Assert.Equal("https://lsco.scene7.com/045415.jpg", picture.ImageUrl);
        Assert.Equal("541 Athletic Taper Jeans", picture.Title);
    }
}
