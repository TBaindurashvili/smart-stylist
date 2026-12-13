using System.IO.Compression;
using SmartStylist.Modules.Catalog.Collection;

namespace SmartStylist.Modules.Catalog.Tests;

/// <summary>Real product pages (Fixtures/pages, saved by "Refresh store samples" with pages) whose JSON-LD has one price and no size.</summary>
public class PageSizesTests
{
    private static ScrapedProduct Read(string file, string url)
    {
        using var gzip = new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "pages", file)), CompressionMode.Decompress);
        return JsonLdProductParser.Parse(new StreamReader(gzip).ReadToEnd(), new Uri(url), "USD")!;
    }

    [Fact]
    public void Barbour_jacket_gets_one_offer_per_size_with_its_stock_and_colour()
    {
        var product = Read("barbour.com-bedale-wax-jacket-MWX0018NY91.html.gz", "https://www.barbour.com/us/bedale-wax-jacket-MWX0018NY91.html");

        Assert.Equal("Bedale® Waxed Jacket", product.Title);
        Assert.True(product.Offers.Count >= 5);
        Assert.All(product.Offers, o => Assert.Equal(425.00m, o.Price));
        Assert.All(product.Offers, o => Assert.Equal("Classic Navy", o.Colour));
        var size30 = Assert.Single(product.Offers, o => o.SizeLabel == "30");
        Assert.False(size30.InStock);
        Assert.True(Assert.Single(product.Offers, o => o.SizeLabel == "32").InStock);
        Assert.Equal(product.Offers.Count, product.Offers.Select(o => o.VariantKey).Distinct().Count());
    }

    [Fact]
    public void Veja_sneaker_reads_the_sizes_people_see()
    {
        var product = Read("veja-store.com-campo-canvas-white-black-CA0120535.html.gz", "https://www.veja-store.com/en_us/p/campo-canvas-white-black-CA0120535.html");

        Assert.Contains(product.Offers, o => o.SizeLabel == "W5");
        Assert.True(product.Offers.Count >= 10);
        Assert.All(product.Offers, o => Assert.Equal(155.00m, o.Price));
        Assert.All(product.Offers, o => Assert.StartsWith("CA0120535#", o.VariantKey));
        // Veja marks a sold-out size on the list item around the button, not on the button.
        Assert.True(Assert.Single(product.Offers, o => o.SizeLabel == "W10 / M8").InStock);
        Assert.False(Assert.Single(product.Offers, o => o.SizeLabel == "M10").InStock);
        Assert.True(Assert.Single(product.Offers, o => o.SizeLabel == "M12.5").InStock);
    }

    [Fact]
    public void Red_wing_boot_reads_sizes_and_the_selected_colour()
    {
        var product = Read("redwingshoes.com-Iron-Ranger-08111.html.gz", "https://www.redwingshoes.com/heritage/mens/Iron-Ranger-08111.html");

        Assert.Contains(product.Offers, o => o.SizeLabel == "5.5");
        Assert.Contains(product.Offers, o => o.SizeLabel == "11.5");
        Assert.All(product.Offers, o => Assert.Equal(349.99m, o.Price));
        Assert.All(product.Offers, o => Assert.Equal("Amber", o.Colour));
    }
}
