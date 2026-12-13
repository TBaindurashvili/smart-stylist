using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Modules.Catalog.Tests;

/// <summary>
/// Broken, empty or hostile pages never give a price. Page parsers return nothing; JSON feed parsers throw only
/// JsonException or FormatException, which the collectors count as a failed page or a failed store and go on.
/// </summary>
public class BadPageTests
{
    public static TheoryData<string> BadPages =>
    [
        "",
        "   ",
        "<html><body>Access denied</body></html>",
        "<script type=\"application/ld+json\">{\"@type\":\"Product\",\"name\":\"Shirt\",\"offers\":{\"price\":</script>",
        "<script type=\"application/ld+json\">{\"@type\":\"Product\",\"name\":\"Shirt\",\"offers\":{\"price\":\"abc\",\"priceCurrency\":\"USD\"}}</script>",
        "<script type=\"application/ld+json\">{\"@type\":\"Product\",\"name\":\"Shirt\",\"offers\":{\"price\":\"-5\",\"priceCurrency\":\"USD\"}}</script>",
        "<script type=\"application/ld+json\">{\"@type\":\"Product\",\"name\":\"Shirt\",\"offers\":{\"price\":\"1e400\",\"priceCurrency\":\"USD\"}}</script>",
        "<script type=\"application/ld+json\">[[[[]]]]</script>",
        "<script type=\"application/ld+json\">null</script>",
        "<script id=\"__NEXT_DATA__\" type=\"application/json\">{\"props\":</script>",
        "{\"products\":[{\"title\":null,\"variants\":\"x\"}]}",
        "\u0000\u0001\u0002 binary",
    ];

    [Theory]
    [MemberData(nameof(BadPages))]
    public void Page_parsers_give_nothing(string page)
    {
        var url = new Uri("https://shop.example.com/products/shirt");
        Assert.Null(Record.Exception(() => JsonLdProductParser.Parse(page, url, "USD")));
        Assert.Null(Record.Exception(() => EmbeddedStateParser.Parse(page, url, "USD")));
        Assert.Empty(JsonLdProductParser.Parse(page, url, "USD")?.Offers ?? []);
        Assert.Empty(EmbeddedStateParser.Parse(page, url, "USD")?.Offers ?? []);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Just a moment...</html>")]
    [InlineData("{\"products\":")]
    [InlineData("{\"products\":[{\"title\":null,\"variants\":\"x\"}]}")]
    [InlineData("{\"products\":[{\"id\":1,\"title\":\"Shirt\",\"handle\":\"shirt\",\"variants\":[{\"id\":2,\"price\":\"oops\"}]}]}")]
    [InlineData("[]")]
    [InlineData("\"products\"")]
    public void Shopify_feed_parser_gives_nothing(string json)
    {
        IReadOnlyList<ScrapedProduct> products = [];
        var error = Record.Exception(() => products = ShopifyFeedParser.Parse(json, new Uri("https://shop.example.com"), "USD"));
        Assert.True(error is null or System.Text.Json.JsonException or FormatException, error?.ToString());
        Assert.All(products, p => Assert.Empty(p.Offers));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"result\":")]
    [InlineData("{\"result\":{\"items\":\"x\"}}")]
    [InlineData("<html>blocked</html>")]
    [InlineData("[1,2]")]
    [InlineData("{\"result\":[]}")]
    public void Uniqlo_parser_gives_nothing(string json)
    {
        var error = Record.Exception(() => Assert.Null(UniqloL2sParser.Parse(json, "E1-000", "https://www.uniqlo.com/us/en/products/E1-000", "USD")));
        Assert.True(error is null or System.Text.Json.JsonException, error?.ToString());
        error = Record.Exception(() => Assert.Null(UniqloL2sParser.ParseDetails(json)));
        Assert.True(error is null or System.Text.Json.JsonException, error?.ToString());
    }
}
