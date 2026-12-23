using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Persistence;

namespace SmartStylist.Modules.Wardrobe.Fit;

public enum FitConfidence
{
    None,
    Low,
    Medium,
    High,
}

/// <param name="Size">The size to buy, or null when the ledger can't say.</param>
/// <param name="Reason">One line on where the advice comes from.</param>
public sealed record SizeAdvice(string? Size, FitConfidence Confidence, string Reason, IReadOnlyList<FitEntry> Evidence)
{
    public static SizeAdvice Unknown(string brand) =>
        new(null, FitConfidence.None, $"No fit records for {brand} yet. Use the size chart, then record how it fits.", []);

    /// <summary>No records for the brand, but the person gave a usual size for this kind of item in the quiz.</summary>
    public static SizeAdvice Usual(string brand, string size, string kind) => kind == "accessory"
        ? new(size, FitConfidence.Low, "One size: nothing to choose.", [])
        : new(size, FitConfidence.Low, $"{size} is their usual {kind} size; no fit records for {brand} yet, so check the size chart.", []);
}

/// <summary>
/// Suggests a size for one person from their fit ledger: the same model first, then the same kind of item, then the
/// brand. With no records for the brand, falls back to their usual size from the style quiz.
/// </summary>
public sealed partial class FitAdvisor(WardrobeDbContext db)
{
    private static readonly string[] LetterSizes = ["XXS", "XS", "S", "M", "L", "XL", "XXL", "XXXL"];
    private static readonly string[] ShoeWords =
        ["shoe", "sneaker", "trainer", "boot", "loafer", "sandal", "heel", "wellington", "welly", "slipper", "mule", "moc", "moccasin", "clog", "espadrille"];
    // No size to choose, so the usual top size must never be offered for them.
    private static readonly string[] OneSizeWords =
        ["scarf", "scarve", "hat", "cap", "beanie", "balaclava", "bag", "tote", "backpack", "wallet", "cardholder", "tag", "keyring",
         "umbrella", "tie", "bandana", "sunglass"];
    private static readonly string[] BottomWords = ["jean", "trouser", "chino", "pant", "short", "skirt", "legging", "jogger"];
    private static readonly string[] TopWords =
        ["tee", "shirt", "polo", "top", "knit", "sweater", "jumper", "cardigan", "hoodie", "hoody", "sweatshirt", "jersey", "jacket",
         "coat", "blazer", "parka", "puffer", "vest", "tank", "dress", "fleece", "gilet", "shell", "anorak", "rollneck", "turtleneck",
         "crewneck", "blouse", "overshirt", "outerwear"];

    internal enum ItemKind { Top, Bottom, Shoe, OneSize }

    public async Task<SizeAdvice> SuggestAsync(long profileId, string brand, string? model, string? category, CancellationToken cancellationToken)
    {
        var profile = await db.StyleProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken);
        var entries = await db.FitEntries.AsNoTracking().Where(e => e.ProfileId == profileId).ToListAsync(cancellationToken);
        var key = Normalize(brand);
        return Suggest(entries.Where(e => key.Length > 0 && Normalize(e.Brand) == key).ToList(), brand, model, category, profile);
    }

    /// <summary>Brand-level advice for many brands at once, for one person.</summary>
    public async Task<IReadOnlyDictionary<string, SizeAdvice>> SuggestForBrandsAsync(long profileId, IEnumerable<string?> brands, CancellationToken cancellationToken)
    {
        var wanted = brands.Where(b => !string.IsNullOrWhiteSpace(b)).Select(b => b!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var entries = await db.FitEntries.AsNoTracking().Where(e => e.ProfileId == profileId).ToListAsync(cancellationToken);
        return wanted.ToDictionary(
            b => b,
            b => Suggest(entries.Where(e => Normalize(e.Brand) == Normalize(b)).ToList(), b, null, null),
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Size advice for many items for one person, reading their ledger once. The item's title stands in for the kind
    /// of item, so the quiz's usual top, bottom or shoe size can apply.
    /// </summary>
    public async Task<Func<string, string, SizeAdvice>> ForPersonAsync(long profileId, CancellationToken cancellationToken)
    {
        var profile = await db.StyleProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken);
        var byBrand = (await db.FitEntries.AsNoTracking().Where(e => e.ProfileId == profileId).ToListAsync(cancellationToken))
            .ToLookup(e => Normalize(e.Brand));
        return (brand, title) => Suggest(byBrand[Normalize(brand)].ToList(), brand, null, title, profile);
    }

    public static SizeAdvice Suggest(IReadOnlyList<FitEntry> brandEntries, string brand, string? model, string? category, StyleProfile? profile = null)
    {
        if (brandEntries.Count == 0)
        {
            return UsualSize(profile, category) is { } usual ? SizeAdvice.Usual(brand, usual.Size, usual.Kind) : SizeAdvice.Unknown(brand);
        }

        var byModel = string.IsNullOrWhiteSpace(model) ? [] : brandEntries.Where(e => Same(e.Model, model)).ToList();
        var byCategory = string.IsNullOrWhiteSpace(category) ? [] : brandEntries.Where(e => Same(e.Category, category)).ToList();

        // A brand's jeans size says nothing about its jackets: with a known kind of item, only records of that kind count.
        var sameKind = string.IsNullOrWhiteSpace(category) ? brandEntries.ToList()
            : brandEntries.Where(e => KindOf(e.Category ?? e.Model) == KindOf(category)).ToList();
        var (evidence, best) = byModel.Count > 0 ? (byModel, FitConfidence.High)
            : byCategory.Count > 0 ? (byCategory, FitConfidence.Medium)
            : (sameKind, FitConfidence.Medium);
        if (evidence.Count == 0)
        {
            return UsualSize(profile, category) is { } usual ? SizeAdvice.Usual(brand, usual.Size, usual.Kind) : SizeAdvice.Unknown(brand);
        }

        var newest = evidence.OrderByDescending(e => e.RecordedOn).ThenByDescending(e => e.Id).ToList();

        if (newest.FirstOrDefault(e => e.Verdict == FitVerdict.Perfect) is { } perfect)
        {
            return new SizeAdvice(perfect.Size, best, $"{perfect.Size}: fitted perfectly ({Describe(perfect)}).", newest);
        }

        if (newest.FirstOrDefault(e => e.Verdict is FitVerdict.Snug or FitVerdict.Roomy) is { } close)
        {
            var feel = close.Verdict == FitVerdict.Snug ? "a little snug" : "a little roomy";
            return new SizeAdvice(close.Size, Lower(best), $"{close.Size}, but it was {feel} ({Describe(close)}).", newest);
        }

        // Only "too small" / "too big" so far: step one letter size away when we can.
        var miss = newest[0];
        var step = miss.Verdict == FitVerdict.TooBig ? -1 : 1;
        var next = Step(miss.Size, step);
        var direction = step < 0 ? "down" : "up";
        return next is null
            ? new SizeAdvice(null, FitConfidence.Low, $"{miss.Size} was {(step < 0 ? "too big" : "too small")} ({Describe(miss)}). Go one size {direction}.", newest)
            : new SizeAdvice(next, FitConfidence.Low, $"{miss.Size} was {(step < 0 ? "too big" : "too small")} ({Describe(miss)}), so try {next}.", newest);
    }

    /// <summary>The quiz's usual size for this kind of item. Needs a category: "Levi's" alone could be jeans or a jacket.</summary>
    private static (string Size, string Kind)? UsualSize(StyleProfile? profile, string? category)
    {
        if (profile is null || string.IsNullOrWhiteSpace(category))
        {
            return null;
        }

        if (KindOf(category) is not { } itemKind)
        {
            return null;
        }

        var (size, kind) = itemKind switch
        {
            ItemKind.OneSize => ("One size", "accessory"),
            ItemKind.Shoe => (profile.ShoeSize, "shoe"),
            ItemKind.Bottom => (profile.BottomSize, "bottoms"),
            _ => (profile.TopSize, "tops"),
        };
        return size is null ? null : (size, kind);
    }

    /// <summary>
    /// The kind of item a title or category names, by whole words: "Pantone Tee" is a top and "Bootcut Jeans" are bottoms.
    /// Bottoms are checked first, and "short" only counts when "sleeve" does not follow it. Null when no word names a kind:
    /// an unknown kind is never assumed to be a top.
    /// </summary>
    internal static ItemKind? KindOf(string? text)
    {
        var words = WordRegex().Matches((text ?? "").ToLowerInvariant()).Select(m => m.Value).ToList();
        bool Is(string word, string stem) => word == stem || word == stem + "s" || word == stem + "es";
        bool Names(string[] stems) => words.Any(w => stems.Any(s => Is(w, s)));
        var bottom = words.Where((w, i) => BottomWords.Any(b => Is(w, b))
            && !(Is(w, "short") && i + 1 < words.Count && words[i + 1].StartsWith("sleeve", StringComparison.Ordinal)));
        return bottom.Any() ? ItemKind.Bottom
            : Names(ShoeWords) ? ItemKind.Shoe
            : Names(OneSizeWords) ? ItemKind.OneSize
            : Names(TopWords) ? ItemKind.Top
            : null;
    }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordRegex();

    private static FitConfidence Lower(FitConfidence confidence) => confidence == FitConfidence.High ? FitConfidence.Medium : FitConfidence.Low;

    private static string Describe(FitEntry e) =>
        string.Join(" ", new[] { e.Brand, e.Model, e.Category }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static string? Step(string size, int step)
    {
        var i = Array.FindIndex(LetterSizes, s => s.Equals(size.Trim(), StringComparison.OrdinalIgnoreCase));
        var j = i + step;
        return i < 0 || j < 0 || j >= LetterSizes.Length ? null : LetterSizes[j];
    }

    private static bool Same(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) && Normalize(a) == Normalize(b);

    /// <summary>"Levi's", "LEVIS" and "levi’s" are one brand.</summary>
    public static string Normalize(string? value) =>
        new string((value ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
