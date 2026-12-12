using System.Globalization;

namespace SmartStylist.Modules.Catalog;

public static class MoneyText
{
    /// <summary>"98.00 USD": one way to show a price on pages, in reasons and in messages.</summary>
    public static string Format(decimal amount, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount:0.00} {currency}").TrimEnd();

    /// <summary>"$78", "£95.50", "120 GEL": how a shopper's screen and a pick show a price.</summary>
    public static string Short(decimal amount, string currency)
    {
        var number = amount == decimal.Truncate(amount)
            ? amount.ToString("#,0", CultureInfo.InvariantCulture)
            : amount.ToString("#,0.00", CultureInfo.InvariantCulture);
        return currency.Trim() switch
        {
            "USD" => "$" + number,
            "GBP" => "£" + number,
            "EUR" => "€" + number,
            var other => $"{number} {other}".TrimEnd(),
        };
    }
}

public static class TextExtensions
{
    /// <summary>Cuts a value to a column's maximum length.</summary>
    public static string Truncate(this string value, int max) => value.Length <= max ? value : value[..max];

    /// <summary>Shortens a value for display, ending it with "…" when it was cut.</summary>
    public static string Ellipsis(this string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    /// <summary>The first line of an error message: enough for a log line or a table cell.</summary>
    public static string FirstLine(this string message) => message.Split('\n', 2)[0].Trim();
}

internal static class PriceExtensions
{
    /// <summary>The middle price, the "usual" price a new one is compared with; null when there are none.</summary>
    public static decimal? Median(this IEnumerable<decimal> prices)
    {
        var sorted = prices.Order().ToList();
        if (sorted.Count == 0)
        {
            return null;
        }

        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }
}
