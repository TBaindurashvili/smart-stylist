namespace SmartStylist.Modules.Picks;

/// <summary>
/// Whether a garment is out of season in Georgia, read from its title. Summer words in winter months and winter words
/// in summer months are out of season. A title with both kinds, or none, has no clear season and is never out of season.
/// Georgia has no daylight saving, so the date passed in is the Georgian calendar date.
/// </summary>
public static class ItemSeason
{
    private static readonly string[] SummerWords =
        ["shorts", "linen", "sandal", "tank", "swim", "bermuda", "espadrille"];

    private static readonly string[] WinterWords =
        ["coat", "parka", "puffer", "down", "knit", "sweater", "jumper", "cardigan", "cashmere", "merino", "wool", "boot",
         "fleece", "shearling", "overcoat", "rollneck", "turtleneck"];

    public static bool OutOfSeason(string title, DateOnly today)
    {
        var words = Words(title);
        var summer = words.Any(w => IsAnyForm(w, SummerWords));
        var winter = words.Any(w => IsAnyForm(w, WinterWords));
        if (summer == winter)
        {
            return false;
        }

        var month = today.Month;
        return summer ? month is 12 or 1 or 2 : month is 6 or 7 or 8;
    }

    internal static string[] Words(string title) =>
        title.ToLowerInvariant().Split([' ', '|', '-', ',', '/', '(', ')'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>"boot" matches "boot" and "boots"; "box" matches "box" and "boxes".</summary>
    private static bool IsAnyForm(string word, string[] stems) =>
        stems.Any(s => word == s || word == s + "s" || word == s + "es");
}
