using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Persistence;

namespace SmartStylist.Modules.Catalog.Tests;

public class StoreReaderTests
{
    private const string Root = "https://shop.example.com";

    private static ShopOptions Shop(string? inbox = null, string currency = "USD") =>
        new() { Key = "example", Name = "Example", BaseUrl = Root, Currency = currency, ProductUrlPattern = "/p/", NewsletterInbox = inbox };

    private static Task<StoreReading> ReadAsync(TestHost host) => host.InScopeAsync(async sp =>
    {
        var db = sp.GetRequiredService<CatalogDbContext>();
        var shop = await db.Shops.SingleAsync(s => s.Key == "example");
        return await sp.GetRequiredService<StoreReader>().ReadAsync(shop, useBrowser: false, CancellationToken.None);
    });

    private static async Task<TestHost> ShopifyStoreAsync(string currency)
    {
        // The sample product page states its prices in GEL.
        var host = new TestHost(Shop(currency: currency));
        await host.InitializeAsync();
        host.Web.Serve($"{Root}/", "<html><script src=\"https://cdn.shopify.com/s/theme.js\"></script></html>");
        // Both requests ask for the currency's country (country=US for USD; none for GEL).
        host.Web.Serve(ShopifyMarket.Localized(new Uri($"{Root}/products.json?limit=5"), currency).ToString(), FixtureFile.Read("shopify-products.json"), "application/json");
        var page = ShopifyFeedParser.Parse(FixtureFile.Read("shopify-products.json"), new Uri(Root), currency)[0].Url;
        host.Web.Serve(ShopifyMarket.Localized(new Uri(page), currency).ToString(), FixtureFile.Read("jsonld-product.html"));
        return host;
    }

    [Fact]
    public async Task A_shopify_store_is_read_from_products_json_and_its_product_page()
    {
        await using var host = await ShopifyStoreAsync("GEL");

        var reading = await ReadAsync(host);

        Assert.Equal("Shopify", reading.Platform);
        Assert.Equal(MethodResult.Works, reading.Check(ReadMethod.ShopifyJson).Result);
        Assert.Equal(MethodResult.Works, reading.Check(ReadMethod.JsonLd).Result);
        Assert.Equal(MethodResult.NotTried, reading.Check(ReadMethod.Email).Result);
        Assert.Equal(ReadMethod.ShopifyJson, reading.Best?.Method);
    }

    [Fact]
    public async Task A_shopify_feed_is_refused_when_the_page_shows_another_currency()
    {
        await using var host = await ShopifyStoreAsync("USD");

        var reading = await ReadAsync(host);

        Assert.Equal(MethodResult.None, reading.Check(ReadMethod.ShopifyJson).Result);
        Assert.Contains("currency mismatch", reading.Check(ReadMethod.ShopifyJson).Detail);
    }

    [Fact]
    public async Task A_store_behind_a_bot_wall_is_named_and_left_to_its_emails()
    {
        await using var host = new TestHost(Shop(inbox: "personal"));
        await host.InitializeAsync();
        const string denied = "<H1>Access Denied</H1> Reference #18.1";
        host.Web.Serve($"{Root}/", HttpStatusCode.Forbidden, denied, ("Server", "AkamaiGHost"));
        host.Web.Serve($"{Root}/products.json?limit=5&country=US", HttpStatusCode.Forbidden, denied, ("Server", "AkamaiGHost"));
        host.Web.Serve($"{Root}/robots.txt", HttpStatusCode.Forbidden, denied, ("Server", "AkamaiGHost"));
        await host.InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<CatalogDbContext>();
            var shop = await db.Shops.SingleAsync();
            db.NewsletterEmails.Add(new NewsletterEmail
            {
                MessageId = "m1", From = "news@shop.example.com", Subject = "Sale", ShopId = shop.Id,
                ReceivedAt = host.Time.GetUtcNow().AddDays(-3), Status = NewsletterStatus.Priced, PricesWritten = 4,
            });
            db.NewsletterEmails.Add(new NewsletterEmail
            {
                MessageId = "m2", From = "news@shop.example.com", Subject = "Our story", ShopId = shop.Id,
                ReceivedAt = host.Time.GetUtcNow().AddDays(-2), Status = NewsletterStatus.NoPrices,
            });
            return await db.SaveChangesAsync();
        });

        var reading = await ReadAsync(host);

        Assert.Equal(MethodResult.Blocked, reading.Check(ReadMethod.ShopifyJson).Result);
        Assert.Contains("Akamai", reading.Check(ReadMethod.ShopifyJson).Detail);
        Assert.Equal(MethodResult.Blocked, reading.Check(ReadMethod.JsonLd).Result);
        Assert.Equal(MethodResult.Works, reading.Check(ReadMethod.Email).Result);
        Assert.Equal("1 of 2 emails in 60 days gave 4 prices", reading.Check(ReadMethod.Email).Detail);
        Assert.Equal(ReadMethod.Email, reading.Best?.Method);
    }

    [Fact]
    public async Task A_store_without_shopify_is_read_from_a_sitemap_product_page()
    {
        await using var host = new TestHost(Shop(currency: "GEL"));
        await host.InitializeAsync();
        host.Web.Serve($"{Root}/", "<html><script>window.__NUXT__={}</script></html>");
        host.Web.Serve($"{Root}/robots.txt", $"Sitemap: {Root}/sitemap.xml", "text/plain");
        host.Web.Serve($"{Root}/sitemap.xml",
            $"""<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>{Root}/p/coat</loc></url></urlset>""", "application/xml");
        host.Web.Serve($"{Root}/p/coat", FixtureFile.Read("jsonld-product.html"));

        var reading = await ReadAsync(host);

        Assert.Equal(MethodResult.None, reading.Check(ReadMethod.ShopifyJson).Result);
        Assert.DoesNotContain($"{Root}/products.json?limit=5&country=US", host.Web.Requested);
        Assert.Equal(MethodResult.Works, reading.Check(ReadMethod.JsonLd).Result);
        Assert.Equal(ReadMethod.JsonLd, reading.Best?.Method);
        Assert.Equal(ShopPlatform.Nuxt, await host.InScopeAsync(async sp => (await sp.GetRequiredService<CatalogDbContext>().Shops.SingleAsync()).Platform));
    }
}
