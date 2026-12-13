using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Wardrobe.Tests;

public class StyleBoardTests
{
    private static StyleProfile Empty() => new() { Name = "Temo", ShopsFor = ShopsFor.Men };

    [Fact]
    public void A_new_profile_shows_no_parts_and_offers_every_one_to_add()
    {
        var p = Empty();

        Assert.Empty(StyleBoard.Shown(p));
        Assert.Equal(Enum.GetValues<BoardPart>(), StyleBoard.Missing(p));
        Assert.Equal("Open to anything, for now.", StyleBoard.Leans(p));
        Assert.Null(StyleBoard.Sizes(p));
    }

    [Fact]
    public void Outfits_lead_and_only_filled_parts_show()
    {
        var p = Empty();
        p.LikedLooks = ["men-camel-coat", "men-roll-neck"];
        p.LovedBrands = ["Sunspel"];
        p.TopSize = "L";
        p.ShoeSize = " EU 44 ";

        Assert.Equal([BoardPart.Outfits, BoardPart.Brands, BoardPart.Sizes], StyleBoard.Shown(p));
        Assert.Equal([BoardPart.Colours, BoardPart.Wants], StyleBoard.Missing(p));
        Assert.Equal("L tops · EU 44 shoes", StyleBoard.Sizes(p));
    }

    [Fact]
    public void Without_outfits_brand_photos_lead()
    {
        var p = Empty();
        p.LovedBrands = ["Sunspel"];
        p.Colours = ["Navy"];

        Assert.Equal(BoardPart.Brands, StyleBoard.Shown(p)[0]);
    }

    [Fact]
    public void Outfits_that_are_gone_or_for_the_other_audience_are_left_out()
    {
        var p = Empty();
        p.LikedLooks = ["women-trench", "no-such-look", "men-polo"];

        Assert.Equal(["men-polo"], StyleBoard.Outfits(p).Select(l => l.Key));
    }

    [Fact]
    public void A_goal_or_a_never_alone_shows_what_they_are_after()
    {
        var p = Empty();
        p.NoGo = ["logo"];
        Assert.Contains(BoardPart.Wants, StyleBoard.Shown(p));

        p = Empty();
        p.Goal = "less sporty";
        Assert.Contains(BoardPart.Wants, StyleBoard.Shown(p));
    }

    [Fact]
    public void Leans_names_the_two_strongest_words()
    {
        var p = Empty();
        p.LikedStyles = ["casual", "classic", "minimal"];

        Assert.Equal("Leans casual and classic.", StyleBoard.Leans(p));
    }

    [Theory]
    [InlineData(BoardPart.Outfits, "looks")]
    [InlineData(BoardPart.Brands, "pieces")]
    [InlineData(BoardPart.Colours, "pieces")]
    [InlineData(BoardPart.Wants, "buy")]
    [InlineData(BoardPart.Sizes, "sizes")]
    public void Each_part_opens_its_own_quiz_step(BoardPart part, string step) =>
        Assert.Equal(step, StyleBoard.QuizStep(part));
}
