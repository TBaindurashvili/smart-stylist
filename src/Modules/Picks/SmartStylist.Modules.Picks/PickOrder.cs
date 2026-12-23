namespace SmartStylist.Modules.Picks;

/// <summary>What the order needs to know about one deal, for one person.</summary>
/// <param name="GapRank">Its place in the wardrobe plan (0 = first gap to fill); null when it fills no gap.</param>
/// <param name="LovedBrand">The person named this brand as one they love.</param>
/// <param name="Score">The personal match score (<see cref="PickJudgement.Score"/>).</param>
/// <param name="RealDiscount">The saving against our own price history, never the shop's claim.</param>
/// <param name="Kind">The kind of item (<see cref="Wardrobe.Style.ItemKinds"/>), which decides its season; null when unknown.</param>
public sealed record OrderFacts(string Brand, string Title, long ProductId, int? GapRank, bool LovedBrand, int Score, decimal? RealDiscount, string? Kind);

/// <summary>
/// The order of a person's deals: gaps in the wardrobe plan first, then loved brands, then the season in Georgia, then
/// the personal score, then the real discount. Big-logo items go last. At most <see cref="PerBrand"/> of the first <see cref="Window"/> places
/// go to one brand, and colours of one product share one place. Nothing is dropped: the rest follow in the same order.
/// Pure: the date is passed in, and equal facts always give the same order.
/// </summary>
public static class PickOrder
{
    /// <summary>The places a person sees first.</summary>
    public const int Window = 12;

    /// <summary>Most places one brand takes within <see cref="Window"/>, while other brands are available.</summary>
    public const int PerBrand = 2;

    public static IReadOnlyList<T> Arrange<T>(IEnumerable<T> items, DateOnly today, Func<T, OrderFacts> facts)
    {
        var ranked = items
            .Select(item => (Item: item, Facts: facts(item)))
            .OrderBy(x => IsBigLogo(x.Facts.Title))
            .ThenBy(x => x.Facts.GapRank ?? int.MaxValue)
            .ThenByDescending(x => x.Facts.LovedBrand)
            .ThenBy(x => ItemSeason.OutOfSeason(x.Facts.Kind ?? "", today))
            .ThenByDescending(x => x.Facts.Score)
            .ThenByDescending(x => x.Facts.RealDiscount ?? 0)
            .ThenBy(x => x.Facts.ProductId)
            .ToList();

        var first = new List<T>();
        var rest = new List<T>();
        var perBrand = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var products = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (item, f) in ranked)
        {
            if (!products.Add(ProductKey(f)))
            {
                rest.Add(item);
                continue;
            }

            var count = perBrand.GetValueOrDefault(f.Brand);
            if (first.Count < Window && count >= PerBrand)
            {
                rest.Add(item);
                continue;
            }

            perBrand[f.Brand] = count + 1;
            first.Add(item);
        }

        first.AddRange(rest);
        return first;
    }

    /// <summary>A title that says "big logo" or "large logo": shown last, never hidden.</summary>
    private static bool IsBigLogo(string title)
    {
        var words = " " + string.Join(' ', ItemSeason.Words(title)) + " ";
        return words.Contains(" big logo ", StringComparison.Ordinal) || words.Contains(" large logo ", StringComparison.Ordinal);
    }

    /// <summary>
    /// The product name: the text before a "|" (the colourway follows it), or the title without its colour words.
    /// Colours of the same product share one key.
    /// </summary>
    private static string ProductKey(OrderFacts facts)
    {
        var name = facts.Title.Split('|')[0];
        var words = ItemSeason.Words(name)
            .Where(w => Wardrobe.Style.Capsule.ColourOf(w) is null);
        return $"{facts.Brand}|{string.Join(' ', words)}".ToLowerInvariant();
    }
}
