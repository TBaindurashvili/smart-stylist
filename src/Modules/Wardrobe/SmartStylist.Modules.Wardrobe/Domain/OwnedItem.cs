namespace SmartStylist.Modules.Wardrobe.Domain;

/// <summary>
/// Something a person already owns and wears. The wardrobe plan counts these per slot (coat, knitwear, jeans...) to see
/// what is missing, and the advice on a deal names one of them it goes with ("goes with your navy chinos").
/// </summary>
public sealed class OwnedItem
{
    public long Id { get; set; }

    public long ProfileId { get; set; }

    /// <summary>A <c>Capsule.Slots</c> key: "coat", "knit", "jeans"...</summary>
    public required string Slot { get; set; }

    /// <summary>One of <c>Looks.Colours</c> names, or null when it doesn't matter.</summary>
    public string? Colour { get; set; }

    /// <summary>What they call it, e.g. "chinos" or "Oxford shirt". Falls back to the slot's name.</summary>
    public string? Name { get; set; }

    public string? Brand { get; set; }

    public DateOnly AddedOn { get; set; }
}
