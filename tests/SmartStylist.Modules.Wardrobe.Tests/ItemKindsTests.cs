using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Wardrobe.Tests;

public class ItemKindsTests
{
    [Fact]
    public void The_shops_product_type_comes_first() =>
        Assert.Equal("Shoes", ItemKinds.Choose("Shoes", "Men's Shirts", "Premier Road Ultra"));

    [Fact]
    public void The_vendor_text_is_used_when_there_is_no_product_type() =>
        Assert.Equal("Men's Sneakers", ItemKinds.Choose(null, "Men's Sneakers", "[S] Court"));

    [Fact]
    public void A_product_type_that_names_no_kind_falls_through_to_the_title() =>
        Assert.Equal("Crewneck Sweater", ItemKinds.Choose("Accessories", null, "Crewneck Sweater"));

    [Fact]
    public void No_source_that_names_a_kind_means_the_kind_is_unknown() =>
        Assert.Null(ItemKinds.Choose(null, "", "Premier Road Ultra"));

    [Fact]
    public void A_shoe_named_only_by_its_product_type_uses_the_shoe_size_never_the_top_size()
    {
        var profile = new StyleProfile { Name = "Temo", TopSize = "L", ShoeSize = "43" };
        var kind = ItemKinds.Choose("Shoes", null, "Premier Road Ultra");

        Assert.Equal("43", FitAdvisor.Suggest([], "Brand", null, kind, profile).Size);
    }

    [Fact]
    public void An_item_with_an_unknown_kind_gets_no_size_even_with_a_usual_top_size()
    {
        var profile = new StyleProfile { Name = "Temo", TopSize = "L" };
        var kind = ItemKinds.Choose(null, null, "Premier Road Ultra");

        Assert.Null(FitAdvisor.Suggest([], "Brand", null, kind, profile).Size);
    }
}
