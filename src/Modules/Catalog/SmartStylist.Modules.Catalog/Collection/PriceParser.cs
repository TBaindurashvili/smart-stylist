using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SmartStylist.Modules.Catalog.Collection;

internal static partial class PriceParser
{
    /// <summary>
    /// Parses prices as shops write them: 59.4, "59.40", "1,299.00", "59,40", "1.299,00", "$59.40".
    /// Returns null for anything that is not one clear positive amount (a negative "-5" is refused, not read as 5): two numbers ("Was $79 Now $59", "2 for $30")
    /// and a lone dot before three digits ("1.299": 1299 or 1.299?) are refused, because a wrong price is worse
    /// than none.
    /// </summary>
    public static decimal? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var numbers = NumberRegex().Matches(raw);
        if (numbers.Count != 1)
        {
            return null;
        }

        var text = numbers[0].Value;
        if (AmbiguousDotRegex().IsMatch(text) || NegativeRegex().IsMatch(raw[..numbers[0].Index]))
        {
            return null;
        }

        var lastDot = text.LastIndexOf('.');
        var lastComma = text.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            // The separator that comes last is the decimal one.
            text = lastComma > lastDot
                ? text.Replace(".", "").Replace(',', '.')
                : text.Replace(",", "");
        }
        else if (lastComma >= 0)
        {
            // "59,40" is a decimal comma; "1,299" is a thousands separator.
            var decimals = text.Length - lastComma - 1;
            text = decimals is 1 or 2 && text.Count(c => c == ',') == 1
                ? text.Replace(',', '.')
                : text.Replace(",", "");
        }

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value > 0
            ? decimal.Round(value, 2, MidpointRounding.AwayFromZero)
            : null;
    }

    public static decimal? Parse(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number when element.TryGetDecimal(out var number) && number > 0
            => decimal.Round(number, 2, MidpointRounding.AwayFromZero),
        JsonValueKind.String => Parse(element.GetString()),
        _ => null,
    };

    [GeneratedRegex(@"\d(?:[\d.,]*\d)?")]
    private static partial Regex NumberRegex();

    /// <summary>A minus sign right before the number, maybe with a currency sign between: "-5", "$-5", "- $5", "−5".</summary>
    [GeneratedRegex(@"[-\u2212]\s*\p{Sc}?\s*$")]
    private static partial Regex NegativeRegex();

    /// <summary>"1.299" or "12.345": one dot and exactly three digits after it, no comma.</summary>
    [GeneratedRegex(@"^\d{1,3}\.\d{3}$")]
    private static partial Regex AmbiguousDotRegex();
}
