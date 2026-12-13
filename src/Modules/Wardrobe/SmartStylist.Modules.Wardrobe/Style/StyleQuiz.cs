using SmartStylist.Modules.Wardrobe.Domain;

namespace SmartStylist.Modules.Wardrobe.Style;

/// <summary>A catalogue brand as the quiz sees it. The host builds these from the quality catalogue.</summary>
public sealed record BrandCard(string Name, IReadOnlyList<string> Styles, IReadOnlyList<string> Categories, bool ForMen, bool ForWomen) : IStyled
{
    public bool Dresses(ShopsFor who) => who switch
    {
        ShopsFor.Men => ForMen,
        ShopsFor.Women => ForWomen,
        _ => ForMen || ForWomen,
    };
}

/// <param name="Liked">Style words of loved brands and liked looks that skipped ones did not cancel out, most frequent first.</param>
/// <param name="Avoided">Style words that came up more in skipped brands and looks than loved ones.</param>
/// <param name="Categories">What the loved brands and liked looks are made of, most frequent first.</param>
public sealed record DetectedStyle(IReadOnlyList<string> Liked, IReadOnlyList<string> Avoided, IReadOnlyList<string> Categories);

/// <param name="Score">Higher fits better; 0 is neutral. Meaningless when Excluded.</param>
/// <param name="Excluded">Never suggest: a skipped brand, a no-go word, or not their clothes.</param>
/// <param name="Reason">One line a person can read.</param>
public sealed record StyleMatch(int Score, bool Excluded, string Reason);

/// <summary>
/// Detects a style from the brands and outfit photos a person loves or skips, and matches a brand (and optionally an item's words)
/// against a profile. Pure functions on the catalogue's Styles and Categories words.
/// </summary>
public static partial class StyleQuiz
{
    public static DetectedStyle Detect(IEnumerable<IStyled> loved, IEnumerable<IStyled> skipped)
    {
        var lovedList = loved.ToList();
        var scores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in lovedList.SelectMany(b => b.Styles))
        {
            scores[word] = scores.GetValueOrDefault(word) + 1;
        }

        foreach (var word in skipped.SelectMany(b => b.Styles))
        {
            scores[word] = scores.GetValueOrDefault(word) - 1;
        }

        var categories = lovedList.SelectMany(b => b.Categories)
            .GroupBy(c => c, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => g.Key)
            .ToList();

        return new DetectedStyle(
            scores.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ThenBy(s => s.Key).Select(s => s.Key).ToList(),
            scores.Where(s => s.Value < 0).OrderBy(s => s.Value).ThenBy(s => s.Key).Select(s => s.Key).ToList(),
            categories);
    }

    /// <summary>How well a brand, or one of its items described by <paramref name="itemText"/>, fits the person.</summary>
    public static StyleMatch Match(StyleProfile profile, BrandCard brand, string? itemText = null)
    {
        if (!brand.Dresses(profile.ShopsFor))
        {
            return new StyleMatch(0, true, $"{brand.Name} does not make clothes for them.");
        }

        if (Has(profile.SkippedBrands, brand.Name))
        {
            return new StyleMatch(0, true, $"{brand.Name} is not them (skipped in the quiz).");
        }

        if (NotForThem(profile.ShopsFor, Words(SexMarks(itemText ?? ""))) is { } notForThem)
        {
            return new StyleMatch(0, true, notForThem);
        }

        var text = Words(string.Join(" ", brand.Categories.Append(itemText ?? "")));
        if (profile.NoGo.FirstOrDefault(n => Words(n).Trim().Length > 0 && text.Contains(Words(n), StringComparison.Ordinal)) is { } noGo)
        {
            return new StyleMatch(0, true, $"No-go: {noGo}.");
        }

        var liked = brand.Styles.Where(s => Has(profile.LikedStyles, s)).ToList();
        var avoided = brand.Styles.Where(s => Has(profile.AvoidedStyles, s)).ToList();
        var wanted = profile.WantedCategories.Where(c => Words(c).Trim().Length > 0 && text.Contains(Words(c), StringComparison.Ordinal)).ToList();
        var loved = Has(profile.LovedBrands, brand.Name);
        // A colour counts only on an item: a brand makes every colour.
        var item = Words(itemText ?? "");
        var colour = profile.Colours.FirstOrDefault(c => Words(c).Trim().Length > 0 && item.Contains(Words(c), StringComparison.Ordinal));

        var score = (loved ? 2 : 0) + liked.Count - 2 * avoided.Count + (wanted.Count > 0 ? 1 : 0) + (colour is null ? 0 : 1);
        var why = new List<string>();
        if (loved) why.Add("a brand they love");
        if (liked.Count > 0) why.Add(string.Join(", ", liked));
        if (wanted.Count > 0) why.Add($"wants {string.Join(", ", wanted)}");
        if (colour is not null) why.Add($"in {colour.ToLowerInvariant()}, a colour they wear");
        if (avoided.Count > 0) why.Add($"but {string.Join(", ", avoided)} is not them");
        return new StyleMatch(score, false, why.Count == 0 ? "Nothing in their style either way." : Capitalize(string.Join("; ", why)) + ".");
    }

    private static readonly string[] WomenWords = [" women ", " woman ", " ladie ", " dress ", " dresse ", " skirt ", " blouse ", " bra ", " mary jane "];
    private static readonly string[] MenWords = [" men ", " man "];
    private static readonly string[] NotPeopleWords = [" dog ", " pet "];

    /// <summary>
    /// An item a brand that dresses both makes for the other sex ("Ivybridge Mini Dress" for a man, "Men's Merino Jumper"
    /// for a woman), or one not worn by people at all ("Saltburn Dog Jumper"). Reads the item's own title and address.
    /// </summary>
    private static string? NotForThem(ShopsFor who, string words) =>
        NotPeopleWords.FirstOrDefault(words.Contains) is { } pet ? $"Not clothing for people ({pet.Trim()})."
        : who == ShopsFor.Men && WomenWords.FirstOrDefault(words.Contains) is not null ? "A women's item; they shop for men's clothes."
        : who == ShopsFor.Women && MenWords.FirstOrDefault(words.Contains) is not null ? "A men's item; they shop for women's clothes."
        : null;

    /// <summary>False for an item made for the other sex, or not for people, read from its title and address.</summary>
    public static bool ForThem(ShopsFor who, string itemText) => NotForThem(who, Words(SexMarks(itemText))) is null;

    /// <summary>
    /// "(W)" and "(M)" after a name mean women's and men's (A.P.C. "Standard shirt (W)"). Only in round brackets:
    /// Thursday Boots' "[W]" means a wide fit.
    /// </summary>
    private static string SexMarks(string text) => ApcCode().Replace(EverlaneCode().Replace(BarbourCode().Replace(
        text.Replace("(W)", " women ", StringComparison.Ordinal).Replace("(M)", " men ", StringComparison.Ordinal),
        m => char.ToUpperInvariant(m.Value[0]) == 'L' ? " women " : " men "),
        m => char.ToLowerInvariant(m.Groups[1].Value[0]) == 'f' ? " women " : " men "),
        m => char.ToLowerInvariant(m.Value[0]) == 'f' ? " women " : " men ");

    /// <summary>Everlane's style-code addresses start with f- (women) or m- (men): /products/f-ftwr-lthr-bt-msride-cog.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\bproducts[/ ]([fm])[- ]", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex EverlaneCode();

    /// <summary>A.P.C.'s codes end the address: h (homme) or f (femme) and five digits, "-h08028_aag"; m is unisex.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"(?<=[\s-])[hf]\d{5}(?=[\s_]|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex ApcCode();

    /// <summary>Barbour's product codes start with L for ladies and M for men ("...-LDR1039TN43.html", "...-MWX2347NY96.html").</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\b[LM][A-Z]{2}\d{4}[A-Z]{2}\d{2}\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex BarbourCode();

    private static bool Has(IEnumerable<string> list, string value) =>
        list.Any(v => string.Equals(v.Trim(), value.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>" word word " in lower case, plural "s" dropped, so " suit " is found in " navy suits ".</summary>
    private static string Words(string text)
    {
        var words = new string(text.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Length > 3 && w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal) ? w[..^1] : w);
        return " " + string.Join(" ", words) + " ";
    }

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
