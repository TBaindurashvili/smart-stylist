using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Catalog.Tests;

public class SizedDealsTests
{
    private static readonly DealAssessment Buy = new(DealVerdict.BuyNow, "", null, null, null, null, null, 30);

    private static DealRow Variant(string size, decimal price, bool? inStock = true) =>
        new(1, "Shop", "Boot", "Brand", "https://shop.test/boot", null, "EUR", price, null,
            new DateOnly(2026, 12, 1), PriceSource.Extension, Buy, $"boot-{size}", size, null, inStock);

    [Fact]
    public void My_size_is_chosen_even_when_another_size_is_cheaper()
    {
        var chosen = SizedDeals.Choose([Variant("EU 42", 100m), Variant("EU 44", 150m)], "EU 44");

        Assert.Equal(SizeFit.Available, chosen!.Fit);
        Assert.Equal("EU 44", chosen.Deal.SizeLabel);
        Assert.Equal(150m, chosen.Deal.Price);
    }

    [Fact]
    public void My_size_sold_out_is_not_shown_and_another_size_is_not_offered_instead()
    {
        var chosen = SizedDeals.Choose([Variant("EU 44", 150m, inStock: false), Variant("EU 42", 100m)], "EU 44");

        Assert.Null(chosen);
    }

    [Fact]
    public void Unknown_stock_is_shown_but_a_known_sold_out_variant_is_not()
    {
        var chosen = SizedDeals.Choose([Variant("EU 44", 150m, inStock: null), Variant("EU 43", 120m, inStock: false)], "EU 44");

        Assert.Equal("EU 44", chosen!.Deal.SizeLabel);
        Assert.Equal(SizeFit.Available, chosen.Fit);
    }

    [Fact]
    public void Without_my_size_every_size_is_unknown_and_the_cheapest_in_stock_is_chosen()
    {
        var chosen = SizedDeals.Choose([Variant("EU 44", 150m), Variant("EU 42", 100m)], null);

        Assert.Equal(SizeFit.Unknown, chosen!.Fit);
        Assert.Equal(100m, chosen.Deal.Price);
    }

    [Fact]
    public void A_us_6_boot_for_an_eu_44_45_person_is_unknown_not_a_fit()
    {
        var chosen = SizedDeals.Choose([Variant("6", 159m)], "EU 44-45");

        Assert.Equal(SizeFit.Unknown, chosen!.Fit);
    }

    [Fact]
    public void A_known_other_size_is_not_available_when_no_size_is_unknown()
    {
        Assert.Null(SizedDeals.Choose([Variant("EU 42", 100m)], "EU 44-45"));
    }
}
