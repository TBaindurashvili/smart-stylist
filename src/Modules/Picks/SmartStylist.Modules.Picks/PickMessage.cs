using System.Net;
using System.Text;
using SmartStylist.Modules.Catalog;
using SmartStylist.Modules.Catalog.Reporting;

namespace SmartStylist.Modules.Picks;

/// <summary>
/// Writes picks for Telegram (HTML) as docs/DESIGN.md describes: a short greeting, then one photo per pick with a
/// caption of what it is, the price, one reason and the person's size.
/// </summary>
public static class PickMessage
{
    /// <summary>More than this a day would be a catalogue, not a pick; the rest wait on the website.</summary>
    public const int MaxPerDay = 5;

    public static string Intro(string person, int count)
    {
        var what = count == 1 ? "1 thing is" : $"{count} things are";
        var text = $"Good morning {E(person)}. {what} worth buying today.";
        return count > MaxPerDay ? $"{text} Here are the best {MaxPerDay}; the rest are on the website." : text;
    }

    /// <summary>The caption under a pick's photo; well under Telegram's 1,024-character limit (the name is cut at 200).</summary>
    public static string Caption(Pick pick)
    {
        var deal = pick.Deal;
        var name = deal.Title.StartsWith(pick.Brand, StringComparison.OrdinalIgnoreCase) ? deal.Title : $"{pick.Brand} {deal.Title}";
        var price = MoneyText.Short(deal.Price, deal.Currency);
        var usual = deal.Assessment.UsualPrice is { } u && u > deal.Price ? $", usually {MoneyText.Short(u, deal.Currency)}" : "";

        var text = new StringBuilder();
        text.Append($"<b>{E(DealHeadline.Tag(deal.Assessment.Verdict))}</b> · {E(name.Ellipsis(200))}\n");
        text.Append($"<b>{E(price)}</b>{E(usual)}\n");
        text.Append($"{E(DealHeadline.Line(deal.Assessment, deal.Price, deal.Currency))}.\n");
        text.Append(SizeLine(pick));
        return text.ToString();
    }

    /// <summary>
    /// The person's size, and a plain warning when the price is for another size: a deal is the cheapest variant of the
    /// day, which may not be the size that fits them.
    /// </summary>
    private static string SizeLine(Pick pick)
    {
        var mine = pick.Size.Size;
        var priced = pick.Deal.SizeLabel;
        if (mine is null)
        {
            return "We don't know your size in this brand yet.";
        }

        return priced is not null && !string.Equals(priced.Trim(), mine.Trim(), StringComparison.OrdinalIgnoreCase)
            ? $"Your size: {E(mine)}. This price is for size {E(priced)}, so check yours."
            : $"Your size: {E(mine)}.";
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
