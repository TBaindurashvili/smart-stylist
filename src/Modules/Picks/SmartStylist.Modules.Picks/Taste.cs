using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Picks.Domain;
using SmartStylist.Modules.Picks.Persistence;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks;

/// <summary>
/// Learns from a person's taps on deals. "Not for me" on an item excludes it for good; each brand's taps move its style
/// score by one point per net tap, at most two either way, so a few taps sharpen picks without overruling the quiz.
/// </summary>
public static class Taste
{
    public const int MaxShift = 2;

    public static StyleMatch Adjust(StyleMatch style, IReadOnlyList<DealReaction> reactions, string brand, long productId)
    {
        if (style.Excluded)
        {
            return style;
        }

        if (reactions.Any(r => r.ProductId == productId && !r.Liked))
        {
            return new StyleMatch(0, true, "You said this one is not for you.");
        }

        var net = reactions.Where(r => string.Equals(r.Brand, brand, StringComparison.OrdinalIgnoreCase)).Sum(r => r.Liked ? 1 : -1);
        var shift = Math.Clamp(net, -MaxShift, MaxShift);
        if (shift == 0)
        {
            return style;
        }

        var why = shift > 0 ? $"you liked {brand} pieces before" : $"you passed on {brand} pieces before";
        return style with { Score = style.Score + shift, Reason = $"{style.Reason.TrimEnd('.')}; {why}." };
    }
}

/// <summary>Saves and reads taps on deals.</summary>
public sealed class Reactions(PicksDbContext db, TimeProvider time)
{
    public Task<List<DealReaction>> ListAsync(long profileId, CancellationToken cancellationToken) =>
        db.DealReactions.AsNoTracking().Where(r => r.ProfileId == profileId).ToListAsync(cancellationToken);

    /// <summary>One tap per item: tapping again changes it, tapping the same again takes it back.</summary>
    public async Task<bool?> TapAsync(long profileId, long productId, string brand, bool liked, CancellationToken cancellationToken)
    {
        var existing = await db.DealReactions.FirstOrDefaultAsync(r => r.ProfileId == profileId && r.ProductId == productId, cancellationToken);
        bool? now = liked;
        if (existing is null)
        {
            db.DealReactions.Add(new DealReaction { ProfileId = profileId, ProductId = productId, Brand = brand, Liked = liked, At = time.GetUtcNow() });
        }
        else if (existing.Liked == liked)
        {
            db.DealReactions.Remove(existing);
            now = null;
        }
        else
        {
            existing.Liked = liked;
            existing.At = time.GetUtcNow();
        }

        await db.SaveChangesAsync(cancellationToken);
        return now;
    }
}
