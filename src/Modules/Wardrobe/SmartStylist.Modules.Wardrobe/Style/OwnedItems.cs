using Microsoft.EntityFrameworkCore;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Persistence;

namespace SmartStylist.Modules.Wardrobe.Style;

/// <summary>What a person owns: listed, added and removed from My wardrobe; read by the plan and the deal advice.</summary>
public sealed class OwnedItems(WardrobeDbContext db, TimeProvider time)
{
    public Task<List<OwnedItem>> ListAsync(long profileId, CancellationToken cancellationToken) =>
        db.OwnedItems.AsNoTracking().Where(o => o.ProfileId == profileId).OrderBy(o => o.Id).ToListAsync(cancellationToken);

    public async Task<OwnedItem> AddAsync(long profileId, string slot, string? colour, string? name, string? brand, CancellationToken cancellationToken)
    {
        if (Capsule.Find(slot) is null)
        {
            throw new ArgumentException($"Unknown kind of item: {slot}.");
        }

        var item = new OwnedItem
        {
            ProfileId = profileId,
            Slot = slot,
            // Only a colour the page offers; free text is cut to what the columns hold.
            Colour = Looks.Colours.FirstOrDefault(c => c.Name.Equals(colour?.Trim(), StringComparison.OrdinalIgnoreCase))?.Name,
            Name = Clean(name, 100),
            Brand = Clean(brand, 200),
            AddedOn = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime),
        };
        db.OwnedItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return item;
    }

    public Task RemoveAsync(long profileId, long id, CancellationToken cancellationToken) =>
        db.OwnedItems.Where(o => o.ProfileId == profileId && o.Id == id).ExecuteDeleteAsync(cancellationToken);

    private static string? Clean(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim() is var v && v.Length > max ? v[..max] : value.Trim();
}
