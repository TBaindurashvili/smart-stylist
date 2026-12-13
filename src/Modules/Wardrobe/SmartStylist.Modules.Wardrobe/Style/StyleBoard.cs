using SmartStylist.Modules.Wardrobe.Domain;

namespace SmartStylist.Modules.Wardrobe.Style;

/// <summary>A part of the My style board. Each one is changed by one step of the quiz.</summary>
public enum BoardPart
{
    Outfits,
    Brands,
    Colours,
    Wants,
    Sizes,
}

/// <summary>
/// What the My style page shows for one person (docs/DESIGN.md, My style): pictures first, a part only when it has
/// something in it, and the quiz step that changes each part.
/// </summary>
public static class StyleBoard
{
    /// <summary>The one line under the name: the two strongest style words.</summary>
    public static string Leans(StyleProfile p) => p.LikedStyles.Count switch
    {
        0 => "Open to anything, for now.",
        1 => $"Leans {p.LikedStyles[0]}.",
        _ => $"Leans {p.LikedStyles[0]} and {p.LikedStyles[1]}.",
    };

    /// <summary>The outfits they liked that still exist and still fit who they shop for, in the order they liked them.</summary>
    public static IReadOnlyList<Look> Outfits(StyleProfile p) =>
        p.LikedLooks.Select(Looks.Find).OfType<Look>().Where(l => l.Dresses(p.ShopsFor)).ToList();

    /// <summary>"L tops · EU 44 shoes", or null when no usual size is set.</summary>
    public static string? Sizes(StyleProfile p)
    {
        var parts = new[] { (p.TopSize, "tops"), (p.BottomSize, "bottoms"), (p.ShoeSize, "shoes") }
            .Where(s => !string.IsNullOrWhiteSpace(s.Item1))
            .Select(s => $"{s.Item1!.Trim()} {s.Item2}")
            .ToList();
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    /// <summary>The parts with something in them, in page order. Outfits lead; without them, brand photos lead.</summary>
    public static IReadOnlyList<BoardPart> Shown(StyleProfile p) =>
        Enum.GetValues<BoardPart>().Where(part => Has(p, part)).ToList();

    /// <summary>The parts still empty, offered as one quiet "Add" line instead of "Not set" filler.</summary>
    public static IReadOnlyList<BoardPart> Missing(StyleProfile p) =>
        Enum.GetValues<BoardPart>().Where(part => !Has(p, part)).ToList();

    /// <summary>The quiz step that changes a part (<c>/quiz/{id}?step=...</c>).</summary>
    public static string QuizStep(BoardPart part) => part switch
    {
        BoardPart.Outfits => "looks",
        BoardPart.Brands or BoardPart.Colours => "pieces",
        BoardPart.Wants => "buy",
        _ => "sizes",
    };

    private static bool Has(StyleProfile p, BoardPart part) => part switch
    {
        BoardPart.Outfits => Outfits(p).Count > 0,
        BoardPart.Brands => p.LovedBrands.Count > 0,
        BoardPart.Colours => p.Colours.Count > 0,
        BoardPart.Wants => p.WantedCategories.Count > 0 || p.NoGo.Count > 0 || !string.IsNullOrWhiteSpace(p.Goal),
        _ => Sizes(p) is not null,
    };
}
