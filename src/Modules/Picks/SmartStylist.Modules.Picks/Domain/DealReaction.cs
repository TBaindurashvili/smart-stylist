namespace SmartStylist.Modules.Picks.Domain;

/// <summary>
/// A person's tap on a deal: "Love it" or "Not for me". Taps sharpen the next picks: an item marked "not for me" is
/// never picked for them again, and a brand's taps move its style score (see <see cref="Taste"/>).
/// </summary>
public sealed class DealReaction
{
    public long Id { get; set; }

    public long ProfileId { get; set; }

    public long ProductId { get; set; }

    /// <summary>The catalogue brand, so taps on one item count for the brand's other items too.</summary>
    public required string Brand { get; set; }

    public bool Liked { get; set; }

    public DateTimeOffset At { get; set; }
}
