using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace SmartStylist.Modules.Catalog.Collection;

/// <summary>A size button or option on a product page: its value, the label people see, and whether it can be bought.</summary>
internal sealed record PageSize(string Value, string Label, bool InStock);

/// <summary>
/// Reads the size picker and the selected colour from a product page's HTML. Salesforce Commerce Cloud shops
/// (Barbour, Veja, Red Wing) publish one Offer without a size in their JSON-LD, but render every size as a button or
/// option: <c>data-attr="size"</c> around <c>data-attr-value</c> elements, or <c>data-type="size"</c> buttons.
/// A size marked disabled, unselectable, sold-out or "out of stock" is not in stock, whether the mark is on the button
/// itself or on its list item (Veja puts <c>disabled sold-out</c> on the <c>&lt;li&gt;</c> around the button).
/// </summary>
internal static class PageSizes
{
    public static IReadOnlyList<PageSize> Read(IHtmlDocument document)
    {
        var elements = document.QuerySelectorAll("[data-attr]")
            .Where(e => string.Equals(e.GetAttribute("data-attr"), "size", StringComparison.OrdinalIgnoreCase))
            .SelectMany(container => container.QuerySelectorAll("[data-attr-value]"))
            .Concat(document.QuerySelectorAll("[data-type='size'][data-value]"));

        return elements
            .Select(e => (Value: (e.GetAttribute("data-attr-value") ?? e.GetAttribute("data-value"))?.Trim(), Label: LabelOf(e), InStock: !Unavailable(e)))
            .Where(s => !string.IsNullOrEmpty(s.Value) && !string.IsNullOrEmpty(s.Label))
            // The same size is often both a hidden <option> and a button: out of stock if either says so.
            .GroupBy(s => s.Value!)
            .Select(g => new PageSize(g.Key, g.First().Label!, g.All(s => s.InStock)))
            .ToList();
    }

    /// <summary>The name of the selected colour swatch, e.g. "Classic Navy"; null when the page marks none.</summary>
    public static string? SelectedColour(IHtmlDocument document)
    {
        var swatch = document.QuerySelectorAll("[data-attr]")
                         .Where(e => string.Equals(e.GetAttribute("data-attr"), "color", StringComparison.OrdinalIgnoreCase))
                         .SelectMany(container => container.QuerySelectorAll(".selected[data-attr-name]"))
                         .FirstOrDefault()
                     ?? document.QuerySelector("[class*='color-swatch--selected'][title]");
        var name = swatch?.GetAttribute("data-attr-name") ?? swatch?.GetAttribute("title")?.Replace("Select ", "", StringComparison.OrdinalIgnoreCase);
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    private static string? LabelOf(IElement element)
    {
        var label = element.GetAttribute("data-display-value") ?? element.TextContent;
        return string.IsNullOrWhiteSpace(label) ? null : string.Join(' ', label.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool Unavailable(IElement element) =>
        Marked(element) || (element.ParentElement is { LocalName: "li" } item && Marked(item));

    private static bool Marked(IElement element) =>
        element.HasAttribute("disabled")
        || element.ClassList.Contains("disabled")
        || element.ClassList.Contains("sold-out")
        || string.Equals(element.GetAttribute("aria-disabled"), "true", StringComparison.OrdinalIgnoreCase)
        || element.ClassList.Contains("unselectable")
        || (element.GetAttribute("aria-label") ?? "").Contains("out of stock", StringComparison.OrdinalIgnoreCase);
}
