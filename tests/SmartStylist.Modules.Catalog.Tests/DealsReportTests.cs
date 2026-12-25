using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Catalog.Tests;

public class DealsReportTests
{
    private static readonly DateOnly Start = new(2026, 10, 1);

    private static List<PricePoint> Days(int count, decimal price, bool onSale = false) =>
        Enumerable.Range(0, count).Select(i => new PricePoint(Start.AddDays(i), price, onSale)).ToList();

    [Fact]
    public void Too_little_history_is_still_learning_but_keeps_the_claimed_discount()
    {
        var a = DealsReport.Assess(Days(5, 100m), 70m, 100m);

        Assert.Equal(DealVerdict.StillLearning, a.Verdict);
        Assert.Equal(0.30m, a.ClaimedDiscount);
        Assert.Null(a.RealDiscount);
        Assert.Equal(6, a.Days);
    }

    [Fact]
    public void Never_been_cheaper_is_buy_now_whatever_the_percentage()
    {
        // Only 5% off: no percentage threshold, the history decides.
        var a = DealsReport.Assess(Days(20, 100m), 95m, null, "USD");

        Assert.Equal(DealVerdict.BuyNow, a.Verdict);
        Assert.StartsWith("Buy now: never been this cheap", a.Reason);
        Assert.Contains("100.00 USD", a.Reason);
    }

    [Fact]
    public void Has_been_cheaper_on_an_item_often_on_sale_is_wait()
    {
        // On sale at 70 every other day: 85 now is below usual, but 70 comes back.
        var history = Enumerable.Range(0, 20)
            .Select(i => new PricePoint(Start.AddDays(i), i % 2 == 0 ? 100m : 70m, i % 2 == 1))
            .ToList();

        var a = DealsReport.Assess(history, 75m, 100m, "USD");

        Assert.Equal(DealVerdict.Wait, a.Verdict);
        Assert.Equal(70m, a.LowestBefore);
        Assert.Equal(Start.AddDays(19), a.LowestOn);
        Assert.StartsWith("Wait: it was 70.00 USD on Oct 20", a.Reason);
    }

    [Fact]
    public void Rare_sale_on_a_usually_full_price_item_is_buy_now_even_if_it_was_cheaper_once()
    {
        var history = Days(30, 100m);
        history[3] = history[3] with { Price = 60m, OnSale = true }; // one flash sale a month ago

        var a = DealsReport.Assess(history, 80m, 100m);

        Assert.Equal(DealVerdict.BuyNow, a.Verdict);
        Assert.StartsWith("Buy now: rarely discounted (on sale 1 of 30 days)", a.Reason);
    }

    [Fact]
    public void On_sale_at_this_price_for_60_own_days_is_a_fake_sale()
    {
        // Always "on sale" at 60 for 60 days: the crossed-out 100 was never the real price.
        var a = DealsReport.Assess(Days(60, 60m, onSale: true), 60m, 100m);

        Assert.Equal(DealVerdict.FakeSale, a.Verdict);
        Assert.Equal(0.40m, a.ClaimedDiscount);
        Assert.Equal(0m, a.RealDiscount);
        Assert.StartsWith("Skip:", a.Reason);
    }

    [Fact]
    public void On_sale_at_this_price_for_59_days_is_still_learning()
    {
        var a = DealsReport.Assess(Days(59, 60m, onSale: true), 60m, 100m);

        Assert.Equal(DealVerdict.StillLearning, a.Verdict);
        Assert.Equal(0.40m, a.ClaimedDiscount);
        Assert.Equal("On sale since we started watching, so we don't know its normal price yet.", a.Reason);
    }

    [Fact]
    public void On_sale_every_day_since_we_started_watching_is_still_learning_not_fake()
    {
        var a = DealsReport.Assess(Days(30, 60m, onSale: true), 60m, 100m);

        Assert.Equal(DealVerdict.StillLearning, a.Verdict);
        Assert.Equal("On sale since we started watching, so we don't know its normal price yet.", a.Reason);
    }

    [Fact]
    public void Seen_at_this_price_without_a_sale_mark_makes_a_sale_at_it_fake()
    {
        var history = Days(3, 60m).Concat(Days(30, 60m, onSale: true).Select((p, i) => p with { Day = Start.AddDays(3 + i) })).ToList();

        var a = DealsReport.Assess(history, 60m, 100m);

        Assert.Equal(DealVerdict.FakeSale, a.Verdict);
    }

    [Fact]
    public void Seen_below_this_price_without_a_sale_mark_makes_a_sale_at_it_fake()
    {
        var history = Days(20, 50m).Concat(Days(30, 60m, onSale: true).Select((p, i) => p with { Day = Start.AddDays(20 + i) })).ToList();

        var a = DealsReport.Assess(history, 60m, 100m);

        Assert.Equal(DealVerdict.FakeSale, a.Verdict);
    }

    [Fact]
    public void Usual_price_without_a_sale_is_not_a_deal()
    {
        Assert.Equal(DealVerdict.UsualPrice, DealsReport.Assess(Days(30, 60m), 60m, null).Verdict);
    }

    [Fact]
    public async Task Lists_a_saved_product_that_dropped_below_its_usual_price()
    {
        var shop = new ShopOptions { Key = "levis", Name = "Levi's", BaseUrl = "https://www.levi.com/US/en_US", Currency = "USD", Enabled = false };
        await using var host = new TestHost(shop);
        await host.InitializeAsync();

        const string url = "https://www.levi.com/US/en_US/jeans/p/045415";
        Task Capture(decimal price) => host.InScopeAsync(sp => sp.GetRequiredService<PageCaptureService>().CaptureAsync(new PageCapture(url, $$"""
            <link rel="canonical" href="{{url}}">
            <script type="application/ld+json">
            {"@type":"Product","sku":"045415","name":"541 Jeans","offers":{"@type":"Offer","price":"{{price}}","priceCurrency":"USD"} }
            </script>
            """), CancellationToken.None));

        for (var day = 0; day < DealsReport.MinHistoryDays; day++)
        {
            await Capture(100m);
            host.Time.Advance(TimeSpan.FromDays(1));
        }

        await Capture(75m);
        var once = Assert.Single(await host.InScopeAsync(sp => sp.GetRequiredService<DealsReport>().BuildAsync(CancellationToken.None)));
        Assert.Equal(DealVerdict.Unverified, once.Assessment.Verdict);

        host.Time.Advance(TimeSpan.FromHours(6));
        await Capture(75m);
        var rows = await host.InScopeAsync(sp => sp.GetRequiredService<DealsReport>().BuildAsync(CancellationToken.None));

        var row = Assert.Single(rows);
        Assert.Equal("541 Jeans", row.Title);
        Assert.Equal(75m, row.Price);
        Assert.Equal(PriceSource.Extension, row.Source);
        Assert.Equal(DealVerdict.BuyNow, row.Assessment.Verdict);
        Assert.Equal(0.25m, row.Assessment.RealDiscount);
    }

    [Fact]
    public async Task Each_size_is_judged_on_its_own_history()
    {
        var shop = new ShopOptions { Key = "levis", Name = "Levi's", BaseUrl = "https://www.levi.com/US/en_US", Currency = "USD", Enabled = false };
        await using var host = new TestHost(shop);
        await host.InitializeAsync();

        const string url = "https://www.levi.com/US/en_US/jeans/p/045415";
        Task Capture(params (string Sku, decimal Price)[] offers) => host.InScopeAsync(sp => sp.GetRequiredService<PageCaptureService>().CaptureAsync(new PageCapture(url, $$"""
            <link rel="canonical" href="{{url}}">
            <script type="application/ld+json">
            {"@type":"Product","sku":"045415","name":"541 Jeans","offers":[{{string.Join(",", offers.Select(o =>
                $$"""{"@type":"Offer","sku":"{{o.Sku}}","price":"{{o.Price}}","priceCurrency":"USD"}"""))}}]}
            </script>
            """), CancellationToken.None));

        // Size 30 was on clearance at 50 every day; size 32 was always 100.
        for (var day = 0; day < DealsReport.MinHistoryDays; day++)
        {
            await Capture(("045415-30", 50m), ("045415-32", 100m));
            host.Time.Advance(TimeSpan.FromDays(1));
        }

        // Size 30 sold out. Size 32 drops to 80: a new low for that size, read twice.
        await Capture(("045415-32", 80m));
        await Capture(("045415-32", 80m));

        var row = Assert.Single(await host.InScopeAsync(sp => sp.GetRequiredService<DealsReport>().BuildAsync(CancellationToken.None)));
        Assert.Equal("045415-32", row.VariantKey);
        Assert.Equal(DealVerdict.BuyNow, row.Assessment.Verdict);
        Assert.Equal(100m, row.Assessment.UsualPrice);
    }

    [Fact]
    public void A_buy_now_read_once_is_unverified()
    {
        var buyNow = DealsReport.Assess(Days(20, 100m), 60m, null, "USD");

        Assert.Equal(DealVerdict.Unverified, DealsReport.RequireSecondRead(buyNow, seenTwice: false).Verdict);
        Assert.Equal(DealVerdict.BuyNow, DealsReport.RequireSecondRead(buyNow, seenTwice: true).Verdict);
    }
}

public class DealsCacheTests
{
    [Fact]
    public async Task Pages_share_one_result_for_a_few_minutes_and_a_failure_is_not_kept()
    {
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(DateTimeOffset.Parse("2026-12-13T08:00:00Z"));
        var cache = new DealsCache(time);
        var builds = 0;
        Task<IReadOnlyList<DealRow>> Build() { builds++; return Task.FromResult<IReadOnlyList<DealRow>>([]); }

        await cache.GetOrBuild(Build);
        await cache.GetOrBuild(Build);
        Assert.Equal(1, builds);

        time.Advance(DealsCache.Lifetime);
        await cache.GetOrBuild(Build);
        Assert.Equal(2, builds);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new DealsCache(time).GetOrBuild(() => Task.FromException<IReadOnlyList<DealRow>>(new InvalidOperationException())));
        var failing = new DealsCache(time);
        _ = failing.GetOrBuild(() => Task.FromException<IReadOnlyList<DealRow>>(new InvalidOperationException()));
        await failing.GetOrBuild(Build);
        Assert.Equal(3, builds);
    }
}

public class DealsCacheScopeTests
{
    [Fact]
    public async Task The_shared_deals_are_read_with_their_own_database_context_not_the_requests()
    {
        // The web pages share one deals result. It used to be read with the context of whichever request asked first;
        // when that request ended early its context was disposed and the next page failed (ObjectDisposedException).
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection("DataSource=:memory:");
        connection.Open();
        var services = new ServiceCollection()
            .AddDbContext<SmartStylist.Modules.Catalog.Persistence.CatalogDbContext>(o => o.UseSqlite(connection).UseSnakeCaseNamingConvention())
            .AddSingleton<TimeProvider>(TimeProvider.System)
            .AddSingleton<DealsCache>()
            .AddScoped<DealsReport>()
            .BuildServiceProvider();
        using (var setup = services.CreateScope())
        {
            await setup.ServiceProvider.GetRequiredService<SmartStylist.Modules.Catalog.Persistence.CatalogDbContext>().Database.EnsureCreatedAsync();
        }

        var request = services.CreateScope();
        var report = request.ServiceProvider.GetRequiredService<DealsReport>();
        request.Dispose(); // the request ended before the shared result was read

        Assert.Empty(await report.VariantsAsync(CancellationToken.None));
    }
}

public class AdultClothingTests
{
    [Theory]
    [InlineData("Classic Leather Shoes - Little Kids", "https://www.reebok.com/products/classic-leather-shoes-little-kids-1")]
    [InlineData("Original Sweatpants", "https://www.gant.com.au/products/boys-original-sweatpants-evening-blue-g811202")]
    [InlineData("FURED Leather Silver", "https://www.veja-store.com/en_us/p/baby-fured-leather-silver-pierre-BA0221788.html")]
    [InlineData("Teens Checked Flannel Shirt", "https://www.gant.com.au/products/teens-checked-flannel-shirt")]
    [InlineData("Mimosa Candle", "https://www.quince.com/home/mimosa-candle")]
    [InlineData("Retinol Youth Renewal Night Cream by Murad", "https://www.quince.com/beauty-&-wellness/murad-night-cream")]
    [InlineData("European Linen Duvet Cover", "https://www.quince.com/home/linen-duvet-cover")]
    public void Childrens_home_and_beauty_items_are_not_deals(string title, string url) =>
        Assert.True(AdultClothing.IsNot(title, url));

    [Theory]
    [InlineData("100% Organic Cotton Terry Towel Button Down Polo", "https://www.quince.com/men/terry-towel-polo")]
    [InlineData("Men's Merino Twisted Stitch Jumper in Navy", "https://www.sunspel.com/products/mens-merino-twisted-stitch-jumper")]
    [InlineData("Kilnwick Quilted Jacket", "https://www.barbour.com/us/kilnwick-quilted-jacket-LQU1933OL71.html")]
    [InlineData("Classic Moc", "https://www.redwingshoes.com/mens/heritage/classic-moc/classic-moc-08800.html")]
    public void Adult_clothes_are(string title, string url) =>
        Assert.False(AdultClothing.IsNot(title, url));
}
