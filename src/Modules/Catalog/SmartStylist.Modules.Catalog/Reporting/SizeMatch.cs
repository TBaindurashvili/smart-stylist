using System.Text.RegularExpressions;

namespace SmartStylist.Modules.Catalog.Reporting;

public enum SizeFit { Available, NotAvailable, Unknown }

// Compares a person's size with a shop's size label. Only the same system is compared:
// letters, waist/length, or EU shoe ranges. US, UK and bare shoe numbers are never converted.
public static class SizeMatch
{
    private static readonly Regex OneSize = new(@"^(ONE ?SIZE|ONE-SIZE|OS|OSFA)$", RegexOptions.Compiled);
    private static readonly Regex Measure = new(@"^(?:W\s*)?(\d{2})(?:\s*[X/]\s*|\s+)(?:L\s*)?(\d{2})$", RegexOptions.Compiled);
    private static readonly Regex EuShoe = new(@"^EU\s*(\d{2})(?:\s*-\s*(\d{2}))?$", RegexOptions.Compiled);
    private static readonly Regex Letter = new(@"^(.+?)(?:\s*-\s*\d{2})?$", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    private static readonly Dictionary<string, string> Letters = new()
    {
        ["XXS"] = "XXS",
        ["XS"] = "XS",
        ["EXTRA SMALL"] = "XS",
        ["S"] = "S",
        ["SMALL"] = "S",
        ["M"] = "M",
        ["MEDIUM"] = "M",
        ["L"] = "L",
        ["LARGE"] = "L",
        ["XL"] = "XL",
        ["EXTRA LARGE"] = "XL",
        ["XXL"] = "XXL",
        ["2XL"] = "XXL",
        ["XX LARGE"] = "XXL",
        ["3XL"] = "3XL",
        ["XXXL"] = "3XL",
        ["XXX LARGE"] = "3XL",
    };

    public static SizeFit Fit(string? mine, string? label)
    {
        var shopLabel = Normalise(label);
        if (shopLabel is null)
        {
            return SizeFit.Unknown;
        }

        if (OneSize.IsMatch(shopLabel))
        {
            return SizeFit.Available;
        }

        var mySize = Parse(Normalise(mine));
        var theirSize = Parse(shopLabel);
        if (mySize is null || theirSize is null || mySize.Kind != theirSize.Kind)
        {
            return SizeFit.Unknown;
        }

        return Overlaps(mySize, theirSize) ? SizeFit.Available : SizeFit.NotAvailable;
    }

    private static string? Normalise(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : Spaces.Replace(trimmed.ToUpperInvariant(), " ");
    }

    private static ParsedSize? Parse(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var measure = Measure.Match(text);
        if (measure.Success)
        {
            return new ParsedSize(SizeKind.Measure, $"W{measure.Groups[1].Value} L{measure.Groups[2].Value}", 0, 0);
        }

        var eu = EuShoe.Match(text);
        if (eu.Success)
        {
            var low = int.Parse(eu.Groups[1].Value);
            var high = eu.Groups[2].Success ? int.Parse(eu.Groups[2].Value) : low;
            return new ParsedSize(SizeKind.Shoe, "EU", low, high);
        }

        var letter = Letter.Match(text);
        if (letter.Success && Letters.TryGetValue(letter.Groups[1].Value, out var canonical))
        {
            return new ParsedSize(SizeKind.Letter, canonical, 0, 0);
        }

        return null;
    }

    private static bool Overlaps(ParsedSize mine, ParsedSize theirs) =>
        mine.Kind == SizeKind.Shoe
            ? mine.Low <= theirs.High && theirs.Low <= mine.High
            : mine.Key == theirs.Key;

    private enum SizeKind { Letter, Measure, Shoe }

    private sealed record ParsedSize(SizeKind Kind, string Key, int Low, int High);
}
