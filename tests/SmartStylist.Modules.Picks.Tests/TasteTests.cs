using SmartStylist.Modules.Picks.Domain;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Tests;

public class TasteTests
{
    private static readonly StyleMatch Neutral = new(1, false, "Minimal.");

    private static DealReaction Tap(long product, string brand, bool liked) => new() { ProfileId = 1, ProductId = product, Brand = brand, Liked = liked };

    [Fact]
    public void Likes_on_a_brand_raise_its_items_but_never_by_more_than_two()
    {
        var taps = new[] { Tap(1, "COS", true), Tap(2, "COS", true), Tap(3, "COS", true) };

        var style = Taste.Adjust(Neutral, taps, "COS", 99);

        Assert.Equal(1 + Taste.MaxShift, style.Score);
        Assert.Equal("Minimal; you liked COS pieces before.", style.Reason);
    }

    [Fact]
    public void Passes_on_a_brand_lower_it_and_other_brands_are_untouched()
    {
        var taps = new[] { Tap(1, "adidas", false) };

        Assert.Equal(0, Taste.Adjust(Neutral, taps, "adidas", 99).Score);
        Assert.Same(Neutral, Taste.Adjust(Neutral, taps, "COS", 99));
    }
}
