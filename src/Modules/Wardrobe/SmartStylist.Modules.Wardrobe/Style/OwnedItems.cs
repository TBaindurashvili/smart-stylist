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
            Colour = Clean(colour),
            Name = Clean(name),
            Brand = Clean(brand),
            AddedOn = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime),
        };
        db.OwnedItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return item;
    }

    public Task RemoveAsync(long profileId, long id, CancellationToken cancellationToken) =>
        db.OwnedItems.Where(o => o.ProfileId == profileId && o.Id == id).ExecuteDeleteAsync(cancellationToken);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
