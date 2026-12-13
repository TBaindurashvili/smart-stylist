using System.Globalization;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Georgia;

/// <summary>An item's cost delivered to Georgia, in GEL, and the parts it is made of.</summary>
/// <param name="Taxed">Over the tax-free limit: 18% VAT and the customs fee are in <see cref="Total"/>.</param>
/// <param name="Weight">The weight shipping was charged on, in kg (a typical weight for this kind of item).</param>
public sealed record GeorgiaCost(decimal Item, decimal Shipping, decimal Fees, decimal Vat, decimal Total, bool Taxed, decimal Weight, DateOnly RatesOn)
{
    /// <summary>"≈ 312 GEL in Georgia".</summary>
    public string Short => $"≈ {Gel(Total)} in Georgia";

    /// <summary>The sum written out, for a tooltip or the item page.</summary>
    public string Explain =>
        $"{Gel(Item)} item + {Gel(Shipping)} shipping ({Weight.ToString("0.#", CultureInfo.InvariantCulture)} kg) + {Gel(Fees)} fees"
        + (Taxed ? $" + {Gel(Vat)} VAT (over 300 GEL)" : " (under 300 GEL: no VAT)")
        + $". Exchange rate of {RatesOn.ToString("d MMM", CultureInfo.InvariantCulture)}; if you order several things in one parcel the limit counts them together.";

    public static string Gel(decimal amount) => $"{Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("#,0", CultureInfo.InvariantCulture)} GEL";
}

/// <summary>
/// Turns a shop price into a delivered price in Georgia: exchange rate, forwarder shipping by a typical weight for the
/// kind of item, the declaration fee, and VAT plus the customs fee above the tax-free limit. Each item is costed as its
/// own parcel; the page says so, and never suggests splitting parcels to stay under the limit.
/// </summary>
public sealed class GeorgiaPrice(IOptions<PicksOptions> options)
{
    /// <summary>Typical shipped weights in kg, by wardrobe slot. Anything else: <see cref="DefaultWeight"/>.</summary>
    private static readonly Dictionary<string, decimal> Weights = new()
    {
        ["coat"] = 1.8m, ["jacket"] = 1.2m, ["knit"] = 0.6m, ["sweat"] = 0.7m, ["shirt"] = 0.4m, ["tee"] = 0.3m,
        ["trousers"] = 0.7m, ["jeans"] = 0.9m, ["dress"] = 0.5m, ["skirt"] = 0.4m, ["boots"] = 2.2m, ["sneakers"] = 1.4m, ["shoes"] = 1.3m,
    };

    private const decimal DefaultWeight = 0.8m;

    /// <summary>Null when the currency has no rate or shipping price configured: no price beats a made-up one.</summary>
    public GeorgiaCost? For(decimal price, string currency, string? title)
    {
        var o = options.Value.Georgia;
        var code = currency.Trim().ToUpperInvariant();
        if (!o.Rates.TryGetValue(code, out var rate) || !o.ShippingPerKg.TryGetValue(code, out var perKg))
        {
            return null;
        }

        var weight = Capsule.Classify(title) is { } slot ? Weights.GetValueOrDefault(slot.Key, DefaultWeight) : DefaultWeight;
        var item = price * rate;
        var shipping = Math.Max(1m, weight) * perKg * rate; // forwarders charge at least 1 kg
        var taxed = item + shipping > o.TaxFreeLimitGel;
        var vat = taxed ? (item + shipping) * o.VatRate : 0m;
        var fees = o.DeclarationFeeGel + (taxed ? o.CustomsFeeGel : 0m);
        return new GeorgiaCost(item, shipping, fees, vat, item + shipping + fees + vat, taxed, Math.Max(1m, weight), o.RatesOn);
    }
}
