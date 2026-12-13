using Microsoft.Extensions.Options;
using SmartStylist.Modules.Picks.Georgia;

namespace SmartStylist.Modules.Picks.Tests;

public class GeorgiaPriceTests
{
    private static readonly GeorgiaPrice Price = new(Options.Create(new PicksOptions()));

    [Fact]
    public void A_cheap_tee_pays_shipping_on_one_kilo_and_no_vat()
    {
        // $40 x 2.586 = 103.44; 1 kg minimum x $4 = 10.34; declaration 10.
        var cost = Price.For(40m, "USD", "Pocket T-shirt")!;

        Assert.False(cost.Taxed);
        Assert.Equal(1m, cost.Weight);
        Assert.Equal(123.78m, Math.Round(cost.Total, 2));
        Assert.Equal("≈ 124 GEL in Georgia", cost.Short);
    }

    [Fact]
    public void Over_300_gel_adds_vat_on_item_and_shipping_and_the_customs_fee()
    {
        // £120 x 3.339 = 400.68; boots 2.2 kg x £5 x 3.339 = 36.73; VAT 18% of 437.41 = 78.73; fees 10 + 20.
        var cost = Price.For(120m, "GBP", "Chelsea Boots in Brown")!;

        Assert.True(cost.Taxed);
        Assert.Equal(78.73m, Math.Round(cost.Vat, 2));
        Assert.Equal(30m, cost.Fees);
        Assert.Equal(546.14m, Math.Round(cost.Total, 2));
        Assert.Contains("VAT (over 300 GEL)", cost.Explain);
    }

    [Fact]
    public void A_currency_without_a_rate_gets_no_price()
    {
        Assert.Null(Price.For(99m, "AUD", "Shield Piqué Polo Shirt"));
    }
}
