using SmartStylist.Modules.Wardrobe.Fit;

namespace SmartStylist.Modules.Wardrobe.Style;

/// <summary>
/// The text that names an item's kind, shared by size, wardrobe slot and season. The shop's product type comes first,
/// then the vendor text, then the title: the first one that names a kind is used. None names a kind: the kind is unknown.
/// </summary>
public static class ItemKinds
{
    public static string? Choose(string? productType, string? vendorText, string? title) =>
        new[] { productType, vendorText, title }
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)
                && (Capsule.Classify(text) is not null || FitAdvisor.KindOf(text) is not null));
}
