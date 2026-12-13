using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks;

/// <summary>
/// One of My wardrobe's "Buy next" cards: a step of the plan with the deal that fills it at a real low, or, when there
/// is none, a photo of something we watch of that kind (never called a deal).
/// </summary>
public sealed record NextBuyCard(PlanStep Step, Pick? Deal, BrandPicture? Watching)
{
    /// <summary>"Navy coat" when the photo is that colour; otherwise just "Coat", so a grey knit is never called beige.</summary>
    public string Title
    {
        get
        {
            var shown = Deal?.Deal.Title ?? Watching?.Title;
            if (shown is null || (Step.Colour is not null && string.Equals(Capsule.ColourOf(shown), Step.Colour, StringComparison.OrdinalIgnoreCase)))
            {
                return Step.Title;
            }

            var one = Step.Slot.One.Replace("pair of ", "", StringComparison.Ordinal);
            return char.ToUpperInvariant(one[0]) + one[1..];
        }
    }
}

public static class NextBuyCards
{
    public const int Shown = 3;

    /// <summary>
    /// The plan's first steps, each with a told pick of that kind, else the closest watched item: a fresh deal their
    /// style allows first (it can still become a "buy now"), then any recent photo; their colour and loved brands first.
    /// </summary>
    public static IReadOnlyList<NextBuyCard> For(StyleProfile profile, WardrobePlan plan, IReadOnlyList<Pick> picks, IReadOnlyList<BrandPicture> recent) =>
        plan.Next.Take(Shown).Select(step =>
        {
            var ofKind = picks.Where(p => Capsule.Classify(p.Deal.Title)?.Key == step.Slot.Key).ToList();
            if (ofKind.Where(p => p.Judgement.Tell).OrderByDescending(p => SameColour(p.Deal.Title, step)).FirstOrDefault() is { } deal)
            {
                return new NextBuyCard(step, deal, null);
            }

            var watched = ofKind
                .Where(p => !p.Style.Excluded && !string.IsNullOrWhiteSpace(p.Deal.ImageUrl))
                .Select(p => new BrandPicture(p.Brand, p.Deal.ImageUrl!, p.Deal.Title, p.Deal.ProductId))
                .Concat(recent.Where(r => Capsule.Classify(r.Title)?.Key == step.Slot.Key));
            var closest = watched
                .OrderByDescending(r => SameColour(r.Title, step))
                .ThenByDescending(r => profile.LovedBrands.Contains(r.Brand, StringComparer.OrdinalIgnoreCase))
                .FirstOrDefault();
            return new NextBuyCard(step, null, closest);
        }).ToList();

    private static bool SameColour(string title, PlanStep step) =>
        step.Colour is not null && string.Equals(Capsule.ColourOf(title), step.Colour, StringComparison.OrdinalIgnoreCase);
}
