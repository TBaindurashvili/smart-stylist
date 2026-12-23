namespace SmartStylist.Web.Components;

/// <summary>
/// The shop marks factory seconds with a "[S]" tag. A second is shown with a label, and its price is never shown as a
/// normal saving, because its comparison price is for a first-quality item.
/// </summary>
public static class FactorySeconds
{
    public static bool Is(string title) => title.StartsWith("[S]", StringComparison.Ordinal);

    public static string Name(string title) => Is(title) ? title[3..].TrimStart() : title;
}
