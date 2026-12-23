using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Modules.Catalog.Tests;

public class JsonLdProductParserTests
{
    private static readonly Uri PageUrl = new("https://shop.example.com/p/oxford-shirt?color=white");

    [Fact]
    public void Variants_given_as_bare_addresses_are_skipped_not_fatal()
    {
        const string html = """
            <script type="application/ld+json">
            {"@type":"ProductGroup","name":"541 Athletic Taper Jeans","hasVariant":["https://www.levi.com/p/1",
              {"@type":"Product","sku":"181810692-32","size":"32x32","offers":{"@type":"Offer","price":"69.50","priceCurrency":"USD"}}]}
            </script>
            """;

        var product = JsonLdProductParser.Parse(html, PageUrl, "USD");

        Assert.Equal(69.50m, Assert.Single(product!.Offers).Price);
    }

    [Fact]
    public void Reads_the_category_as_product_type()
    {
        const string html = """
            <script type="application/ld+json">
            {"@type":"Product","name":"Court","category":"Sneakers","offers":{"@type":"Offer","price":"120.00","priceCurrency":"USD"}}
            </script>
            """;

        var product = JsonLdProductParser.Parse(html, PageUrl, "USD");

        Assert.Equal("Sneakers", product!.ProductType);
    }

    [Fact]
    public void Offers_sharing_the_product_sku_are_all_kept()
    {
        const string html = """
            <script type="application/ld+json">
            {"@type":"Product","name":"Field Jacket","sku":"FJ-1","offers":[
              {"@type":"Offer","price":"80.00","priceCurrency":"usd"},
              {"@type":"Offer","price":"40.00","priceCurrency":"usd"}]}
            </script>
            """;

        var product = JsonLdProductParser.Parse(html, PageUrl, "USD");

        Assert.Equal([80.00m, 40.00m], product!.Offers.Select(o => o.Price));
        Assert.Equal(["FJ-1", "FJ-1#1"], product.Offers.Select(o => o.VariantKey));
        Assert.All(product.Offers, o => Assert.Equal("USD", o.Currency));
    }

    [Fact]
    public void Reads_product_with_offer_per_size_and_strikethrough_price()
    {
        var product = JsonLdProductParser.Parse(FixtureFile.Read("jsonld-product.html"), PageUrl, "USD");

        Assert.NotNull(product);
        Assert.Equal("Oxford Shirt & Tie", product.Title);
        Assert.Equal("OX-1", product.ExternalId);
        Assert.Equal("https://shop.example.com/p/oxford-shirt", product.Url);
        Assert.Equal("Tommy Hilfiger", product.Brand);
        Assert.Equal("https://cdn.example.com/ox1.jpg", product.ImageUrl);
        Assert.Equal(2, product.Offers.Count);

        var medium = product.Offers[0];
        Assert.Equal("OX-1-M", medium.VariantKey);
        Assert.Equal("M", medium.SizeLabel);
        Assert.Equal(169.50m, medium.Price);
        Assert.Equal(339m, medium.ListPrice);
        Assert.Equal("GEL", medium.Currency);
        Assert.True(medium.InStock);

        var large = product.Offers[1];
        Assert.Equal("L", large.SizeLabel);
        Assert.Null(large.ListPrice);
        Assert.False(large.InStock);
    }

    [Fact]
    public void Reads_product_group_variants_inside_graph()
    {
        var product = JsonLdProductParser.Parse(FixtureFile.Read("jsonld-productgroup.html"), PageUrl, "USD");

        Assert.NotNull(product);
        Assert.Equal("18181-0000", product.ExternalId);
        Assert.Equal("Levi's", product.Brand);
        Assert.Equal("https://cdn.example.com/541.jpg", product.ImageUrl);
        Assert.Collection(product.Offers,
            o => { Assert.Equal("W36 L34", o.SizeLabel); Assert.Equal(59.40m, o.Price); Assert.True(o.InStock); },
            o => { Assert.Equal("181810001-3432", o.VariantKey); Assert.Equal(1099m, o.Price); Assert.False(o.InStock); });
    }

    [Fact]
    public void Uses_low_price_of_aggregate_offer()
    {
        var product = JsonLdProductParser.Parse(FixtureFile.Read("jsonld-aggregate.html"), PageUrl, "GEL");

        var offer = Assert.Single(product!.Offers);
        Assert.Equal(129m, offer.Price);
        Assert.Equal("USD", offer.Currency);
        Assert.Equal("TJ-9", product.ExternalId);
    }

    [Fact]
    public void Falls_back_to_price_meta_tags_when_json_ld_is_broken()
    {
        var product = JsonLdProductParser.Parse(FixtureFile.Read("meta-only.html"), PageUrl, "USD");

        Assert.NotNull(product);
        Assert.Equal("Wool Sweater", product.Title);
        var offer = Assert.Single(product.Offers);
        Assert.Equal(89.90m, offer.Price);
        Assert.Equal("EUR", offer.Currency);
    }

    [Fact]
    public void Returns_null_when_page_has_no_price() =>
        Assert.Null(JsonLdProductParser.Parse(FixtureFile.Read("no-price.html"), PageUrl, "USD"));

    [Fact]
    public void Reads_schema_org_microdata()
    {
        var product = JsonLdProductParser.Parse(FixtureFile.Read("microdata.html"), PageUrl, "USD");

        Assert.NotNull(product);
        Assert.Equal("Linen Shirt", product.Title);
        Assert.Equal("LS-77", product.ExternalId);
        Assert.Equal("Massimo", product.Brand);
        var offer = Assert.Single(product.Offers);
        Assert.Equal(149m, offer.Price);
        Assert.Equal("GEL", offer.Currency);
        Assert.True(offer.InStock);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://evil.example/p/1")]
    public void A_canonical_link_off_the_shop_or_not_http_is_ignored(string canonical)
    {
        var html = $$$"""
            <link rel="canonical" href="{{{canonical}}}">
            <script type="application/ld+json">{"@type":"Product","sku":"1","name":"Shirt","offers":{"price":"50","priceCurrency":"USD"}}</script>
            """;

        var product = JsonLdProductParser.Parse(html, new Uri("https://www.shop.example/p/1"), "USD");

        Assert.Equal("https://www.shop.example/p/1", product!.Url);
    }
}
