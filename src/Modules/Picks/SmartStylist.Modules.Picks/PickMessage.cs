using System.Globalization;
using System.Net;
using System.Text;

namespace SmartStylist.Modules.Picks;

/// <summary>Writes picks as a Telegram message (HTML): what, the price, and the reason for price, style and size.</summary>
public static class PickMessage
{
    /// <summary>More than this would be a catalogue, not a pick; the rest are named by count.</summary>
    public const int MaxPerMessage = 8;

    /// <summary>Telegram refuses messages over 4,096 characters; this leaves room for the closing line.</summary>
    public const int MaxLength = 3_900;

    public static string Telegram(string person, IReadOnlyList<Pick> picks)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"<b>{(picks.Count == 1 ? "1 pick" : $"{picks.Count} picks")} for {E(person)}</b>\n");
        text.Append("Each is in your style, at a price near its real low. The price is the lowest of any size: check yours.\n");
        var shown = 0;
        foreach (var pick in picks.Take(MaxPerMessage))
        {
            var block = Block(shown + 1, pick);
            if (text.Length + block.Length > MaxLength)
            {
                break;
            }

            text.Append(block);
            shown++;
        }

        if (picks.Count > shown)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n…and {picks.Count - shown} more on the Picks page.\n");
        }

        return text.ToString();
    }

    private static string Block(int number, Pick pick)
    {
        var deal = pick.Deal;
        var usual = deal.Assessment.UsualPrice is { } u ? $" (usually {Money(u, deal.Currency)})" : "";
        return string.Create(CultureInfo.InvariantCulture, $"""

            {number}. <a href="{E(deal.Url)}">{E(deal.Title)}</a>
            {E(pick.Brand)} · {E(deal.ShopName)} · <b>{Money(deal.Price, deal.Currency)}</b>{usual}
            Price: {E(deal.Assessment.Reason)}
            Style: {E(pick.Style.Reason)}
            Size: {E(pick.Size.Reason)}

            """);
    }

    private static string Money(decimal amount, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount:0.00} {currency}").TrimEnd();

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
