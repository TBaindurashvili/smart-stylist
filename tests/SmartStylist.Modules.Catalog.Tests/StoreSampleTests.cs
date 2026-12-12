using System.IO.Compression;
using System.Text.Json;
using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Modules.Catalog.Tests;

/// <summary>
/// Real pages saved from each working store (the "Refresh store samples" workflow). A parser change that stops
/// reading a real store fails here, instead of the store silently returning nothing.
/// </summary>
public class StoreSampleTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "stores");

    private sealed record Sample(string Shop, string Currency, string? PageUrl, string? PageTitle, string? PageCurrency);

    private static IReadOnlyList<Sample> Manifest() =>
        JsonSerializer.Deserialize<List<Sample>>(File.ReadAllText(Path.Combine(Folder, "stores.json")))!;

    public static TheoryData<string> Shops() => new(Manifest().Select(s => s.Shop));

    private static string? ReadGzip(string name)
    {
        var path = Path.Combine(Folder, name);
        if (!File.Exists(path))
        {
            return null;
        }

        using var gzip = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
        return new StreamReader(gzip).ReadToEnd();
    }

    [Theory]
    [MemberData(nameof(Shops))]
    public void Reads_the_real_store_sample(string shop)
    {
        var sample = Manifest().Single(s => s.Shop == shop);
        var feed = ReadGzip($"{shop}.json.gz");
        var page = ReadGzip($"{shop}.html.gz");
        Assert.True(feed is not null || page is not null, $"{shop} has no saved products.json or product page");

        if (feed is not null)
        {
            var products = ShopifyFeedParser.Parse(feed, new Uri($"https://{shop}.example"), sample.Currency);
            Assert.NotEmpty(products);
            Assert.All(products, p => Assert.False(string.IsNullOrWhiteSpace(p.Title)));
            Assert.Contains(products, p => p.Offers.Any(o => o.Price > 0 && o.Currency == sample.Currency));
        }

        if (page is not null)
        {
            var product = JsonLdProductParser.Parse(page, new Uri(sample.PageUrl!), sample.Currency);
            Assert.NotNull(product);
            Assert.Equal(sample.PageTitle, product.Title);
            Assert.NotEmpty(product.Offers);
            Assert.All(product.Offers, o => Assert.True(o.Price > 0));
            Assert.Equal(sample.PageCurrency, product.Offers[0].Currency);
        }
    }

    [Fact]
    public void Every_store_the_daily_crawl_reads_has_a_sample()
    {
        var catalogue = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalogue.json")));
        var sampled = Manifest().Select(s => s.Shop).ToHashSet();
        var crawled = catalogue.RootElement.GetProperty("Catalog").GetProperty("Shops").EnumerateArray()
            .Where(s => !(s.TryGetProperty("Enabled", out var enabled) && !enabled.GetBoolean()))
            .Where(s => !(s.TryGetProperty("Dropped", out var dropped) && dropped.GetBoolean()))
            .Where(s => !(s.TryGetProperty("Strategy", out var strategy) && strategy.GetString() == "UniqloApi")) // own tests
            .Where(s => !s.TryGetProperty("Egress", out _))   // geo shops: blocked from the runner, prices from emails
            .Select(s => s.GetProperty("Key").GetString()!)
            .ToList();

        var missing = crawled.Where(k => !sampled.Contains(k)).ToList();
        Assert.True(missing.Count == 0, $"No saved sample for: {string.Join(", ", missing)}. Run the \"Refresh store samples\" workflow.");
    }
}
