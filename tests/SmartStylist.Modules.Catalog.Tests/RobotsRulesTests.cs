using System.Net;
using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Modules.Catalog.Tests;

/// <summary>A RobotsCache over a fake web: robots.txt answers 404 unless a test serves one.</summary>
internal sealed class TestRobots(HttpMessageHandler web) : IHttpClientFactory
{
    public static RobotsCache None => new(new TestRobots(new NotFound()));

    public HttpClient CreateClient(string name) => new(web, disposeHandler: false);

    private sealed class NotFound : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

public class RobotsRulesTests
{
    private const string Robots = """
        User-agent: Googlebot
        Disallow: /

        User-agent: *
        Disallow: /checkout
        Disallow: /*?*sort=
        Disallow: /search$
        Allow: /checkout/help
        Sitemap: https://shop.example.com/sitemap.xml
        """;

    [Theory]
    [InlineData("/products/oxford-shirt", true)]
    [InlineData("/checkout", false)]
    [InlineData("/checkout/cart", false)]
    [InlineData("/checkout/help", true)]
    [InlineData("/collections/men?page=2&sort=price", false)]
    [InlineData("/search", false)]
    [InlineData("/search/shirts", true)]
    public void Reads_the_rules_for_every_robot(string path, bool allowed) =>
        Assert.Equal(allowed, RobotsRules.Parse(Robots).IsAllowed(path));

    [Fact]
    public async Task The_fetcher_refuses_a_disallowed_page_without_requesting_it()
    {
        var web = new FakeWeb();
        web.Serve("https://shop.example.com/robots.txt", "User-agent: *\nDisallow: /products.json", "text/plain");
        var fetcher = new HttpPageFetcher(new HttpClient(web), new EgressRouter(Microsoft.Extensions.Options.Options.Create(new CatalogOptions())),
            new RobotsCache(new TestRobots(web)));

        await Assert.ThrowsAsync<DisallowedByRobotsException>(() =>
            fetcher.GetPageAsync(new Uri("https://shop.example.com/products.json?limit=5"), CancellationToken.None));
        Assert.DoesNotContain("https://shop.example.com/products.json?limit=5", web.Requested);
    }
}
