using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Persistence;
using SmartStylist.Modules.Catalog.Tips;

namespace SmartStylist.Modules.Catalog.Tests;

public class TipTests
{
    private const string EverlaneTee = "https://www.everlane.com/products/mens-organic-cotton-crew-tee-black";

    private static readonly IReadOnlyList<RedditPost> Sample = RedditListing.Parse(FixtureFile.Read("reddit/frugalmalefashion-new.json"));

    private static RedditPost Post(string id) => Sample.Single(p => p.Id == id);

    private static CatalogOptions Shipped() =>
        new ConfigurationBuilder().AddQualityCatalogue().Build().GetSection(CatalogOptions.SectionName).Get<CatalogOptions>()!;

    private static TipLead? Match(string id)
    {
        var options = Shipped();
        return TipMatcher.Match(Post(id), new QualityCatalogue(Options.Create(options)), options.Shops);
    }

    [Fact]
    public void Reads_posts_and_their_links_and_skips_removed_ones()
    {
        Assert.Equal(7, Sample.Count);
        Assert.DoesNotContain(Sample, p => p.Id == "t0005");
        Assert.Equal("[Huckberry] Taylor Stitch Chore Coat & Jacks, up to 40% off", Post("t0003").Title);
        Assert.Equal("huckberry.com", Assert.Single(Post("t0003").Links).Host);
        Assert.Empty(Post("t0006").Links);
    }

    [Fact]
    public void A_listing_that_is_not_one_is_an_error_not_an_empty_run() =>
        Assert.Throws<FormatException>(() => RedditListing.Parse("""{"error": 403}"""));

    [Fact]
    public void A_product_link_on_the_brands_shop_becomes_a_clean_shop_address()
    {
        var lead = Match("t0001")!;

        Assert.Equal("everlane", lead.Brand.Key);
        Assert.Equal("everlane", lead.Shop!.Key);
        Assert.Equal(EverlaneTee, lead.ProductPage!.AbsoluteUri); // no tracking or code parameters
    }

    [Fact]
    public void Posts_without_a_catalogue_brand_are_ignored()
    {
        Assert.Null(Match("t0004")); // Nike
        Assert.Null(Match("t0006")); // daily thread
    }

    [Fact]
    public void A_sale_page_or_another_shop_is_a_brand_only_lead()
    {
        var todd = Match("t0002")!;
        Assert.Equal("toddsnyder", todd.Brand.Key);
        Assert.Null(todd.ProductPage);

        var taylor = Match("t0003")!;
        Assert.Equal("taylorstitch", taylor.Brand.Key);
        Assert.Null(taylor.ProductPage);
    }

    private static readonly ShopOptions Everlane = new() { Key = "everlane", Name = "Everlane", BaseUrl = "https://www.everlane.com", Currency = "USD" };
    private static readonly ShopOptions ToddSnyder = new() { Key = "toddsnyder", Name = "Todd Snyder", BaseUrl = "https://www.toddsnyder.com", Enabled = false, BlockedBy = "Cloudflare" };
    private static readonly ShopOptions Uniqlo = new() { Key = "uniqlo", Name = "Uniqlo", BaseUrl = "https://www.uniqlo.com/us/en", Strategy = CollectorStrategy.UniqloApi, ProductUrlPattern = "/us/en/products/" };

    private static BrandOptions Brand(string key, string name) => new() { Key = key, Name = name, Shops = [key] };

    private static string TeePage(decimal price, string currency = "USD") => $$"""
        <link rel="canonical" href="{{EverlaneTee}}">
        <script type="application/ld+json">
        {"@type":"Product","sku":"tee-black","name":"The Organic Cotton Crew","brand":"Everlane","offers":{"@type":"Offer","price":"{{price}}","priceCurrency":"{{currency}}","availability":"https://schema.org/InStock"} }
        </script>
        """;

    private static async Task<TestHost> HostAsync()
    {
        var host = new TestHost([Brand("everlane", "Everlane"), Brand("toddsnyder", "Todd Snyder"), Brand("uniqlo", "Uniqlo")], Everlane, ToddSnyder, Uniqlo);
        await host.InitializeAsync();
        host.Reddit.Posts = Sample;
        return host;
    }

    private static Task<TipRun> RunAsync(TestHost host) =>
        host.InScopeAsync(sp => sp.GetRequiredService<TipCheckService>().RunAsync(CancellationToken.None));

    [Fact]
    public async Task A_lead_is_read_on_the_shop_and_is_not_a_deal_until_the_usual_checks_pass()
    {
        await using var host = await HostAsync();
        host.Web.Serve(EverlaneTee, TeePage(18m));

        var run = await RunAsync(host);

        Assert.Equal(7, run.PostsRead);
        Assert.Equal(["t0001", "t0002", "t0007", "t0008"], run.Leads.Select(l => l.PostId));
        Assert.Single(host.Web.Requested, u => u.StartsWith(EverlaneTee, StringComparison.Ordinal));
        Assert.DoesNotContain(host.Web.Requested, u => u.Contains("code=", StringComparison.Ordinal) || u.Contains("toddsnyder", StringComparison.Ordinal));
        Assert.Contains("Watching the price: day 1 of 14", run.Leads[0].Outcome);
        Assert.Equal("page already read in this run", run.Leads[3].Outcome);
        Assert.StartsWith("no product page", run.Leads[1].Outcome); // a sale page: brand-only
        Assert.Contains("API", run.Leads[2].Outcome);

        var snapshot = Assert.Single(await host.InScopeAsync(sp => sp.GetRequiredService<CatalogDbContext>().PriceSnapshots.ToListAsync()));
        Assert.Equal(PriceSource.Crawl, snapshot.Source);
        Assert.Equal(1, snapshot.SeenCount); // one read: the next collect gives the second, history does the rest
    }

    [Fact]
    public async Task A_page_priced_in_another_currency_is_not_kept()
    {
        await using var host = await HostAsync();
        host.Web.Serve(EverlaneTee, TeePage(50m, "GEL"));

        var run = await RunAsync(host);

        Assert.False(run.Leads[0].Read);
        Assert.Contains("OtherCurrency", run.Leads[0].Outcome);
        Assert.Empty(await host.InScopeAsync(sp => sp.GetRequiredService<CatalogDbContext>().PriceSnapshots.ToListAsync()));
    }

    [Fact]
    public async Task A_shop_page_that_fails_is_reported_and_the_run_goes_on()
    {
        await using var host = await HostAsync();

        var run = await RunAsync(host);

        Assert.StartsWith("shop page not read", run.Leads[0].Outcome);
        Assert.Equal(4, run.Leads.Count);
    }

    /// <summary>Answers each request with the next canned response.</summary>
    private sealed class Script(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
    {
        private int _next;

        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var (status, body) = responses[_next++];
            var response = new HttpResponseMessage(status) { Content = new StringContent(body) };
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero);
            return Task.FromResult(response);
        }
    }

    private static readonly TipOptions Credentials = new() { ClientId = "id", ClientSecret = "secret", Username = "temo" };

    [Fact]
    public async Task Reddit_is_read_with_an_app_token_and_a_named_agent_and_a_429_is_tried_once_more()
    {
        var web = new Script(
            (HttpStatusCode.OK, """{"access_token":"tok","token_type":"bearer"}"""),
            (HttpStatusCode.TooManyRequests, ""),
            (HttpStatusCode.OK, FixtureFile.Read("reddit/frugalmalefashion-new.json")));
        var client = new RedditClient(new HttpClient(web), Options.Create(Credentials));

        var posts = await client.NewPostsAsync(CancellationToken.None);

        Assert.Equal(7, posts.Count);
        Assert.Equal("https://oauth.reddit.com/r/frugalmalefashion/new?limit=100&raw_json=1", web.Requests[2].RequestUri!.ToString());
        Assert.Equal("Bearer", web.Requests[2].Headers.Authorization!.Scheme);
        Assert.Equal("server:wearworth-tips:1.0 (by /u/temo)", string.Join(" ", web.Requests[2].Headers.GetValues("User-Agent")));
    }

    [Fact]
    public async Task Reddit_failing_twice_is_an_error_not_an_empty_run()
    {
        var web = new Script(
            (HttpStatusCode.OK, """{"access_token":"tok"}"""),
            (HttpStatusCode.ServiceUnavailable, ""),
            (HttpStatusCode.ServiceUnavailable, ""));
        var client = new RedditClient(new HttpClient(web), Options.Create(Credentials));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.NewPostsAsync(CancellationToken.None));
        Assert.Equal(3, web.Requests.Count);
    }

    [Fact]
    public async Task A_refused_app_says_so()
    {
        var web = new Script((HttpStatusCode.Unauthorized, """{"error":401}"""));
        var client = new RedditClient(new HttpClient(web), Options.Create(Credentials));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.NewPostsAsync(CancellationToken.None));
        Assert.Contains("401", error.Message);
        Assert.Single(web.Requests);
    }
}
