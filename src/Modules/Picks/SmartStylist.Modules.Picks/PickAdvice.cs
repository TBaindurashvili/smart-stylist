using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks;

/// <summary>
/// The stylist's one line under a deal, for one person: the price fact, their size, and what it means for their
/// wardrobe. Only facts the app has: no size, no wardrobe or too little history leaves that part out.
/// </summary>
public static class PickAdvice
{
    /// <example>"Lowest price in 30 days, in your size M, and it goes with your navy chinos. Fills a gap: you have no knitwear yet."</example>
    public static string Why(DealRow deal, SizeAdvice? size, ItemAdvice? wardrobe)
    {
        var price = DealHeadline.Line(deal.Assessment, deal.Price, deal.Currency);
        if (wardrobe is { Skip: true })
        {
            return $"{price}, but {Lower(wardrobe.Line)}";
        }

        var line = price;
        if (size?.Size is { } s)
        {
            line += s.Equals("One size", StringComparison.OrdinalIgnoreCase) ? ", one size" : $", in your size {s}";
        }

        if (wardrobe?.GoesWith is { } with)
        {
            line += $", and it goes with {with}";
        }

        line += ".";
        if (wardrobe is { FillsGap: true, Gap: { } gap })
        {
            line += $" Fills a gap: {gap}.";
        }

        return line;
    }

    private static string Lower(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..];
}
