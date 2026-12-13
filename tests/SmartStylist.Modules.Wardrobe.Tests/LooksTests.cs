using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Wardrobe.Tests;

public class LooksTests
{
    private static readonly BrandCard Cos = new("COS", ["minimal", "modern"], ["knitwear", "trousers", "coats"], true, true);

    [Fact]
    public void Every_look_has_a_photo_name_and_catalogue_words()
    {
        Assert.Equal(Looks.All.Count, Looks.All.Select(l => l.Key).Distinct().Count());
        Assert.All(Looks.All, l =>
        {
            Assert.NotEmpty(l.Styles);
            Assert.NotEmpty(l.Categories);
            Assert.NotEqual(ShopsFor.Both, l.For);
            Assert.Equal($"looks/{l.Key}.jpg", l.Photo);
        });
    }

    [Fact]
    public void Each_person_sees_their_own_looks_and_both_take_turns()
    {
        Assert.All(Looks.For(ShopsFor.Men), l => Assert.Equal(ShopsFor.Men, l.For));
        Assert.All(Looks.For(ShopsFor.Women), l => Assert.Equal(ShopsFor.Women, l.For));

        var both = Looks.For(ShopsFor.Both);
        Assert.Equal(Looks.All.Count, both.Count);
        Assert.Equal(ShopsFor.Women, both[0].For);
        Assert.Equal(ShopsFor.Men, both[1].For);
    }

    [Fact]
    public void Liked_looks_and_loved_brands_add_up_and_skipped_looks_take_away()
    {
        var rollNeck = Looks.Find("men-roll-neck")!;
        var whiteCoat = Looks.Find("men-white-coat")!;
        var hoodie = Looks.Find("men-hoodie-cargo")!;

        var style = StyleQuiz.Detect([rollNeck, whiteCoat, Cos], [hoodie]);

        Assert.Equal("minimal", style.Liked[0]); // 3 votes
        Assert.Contains("modern", style.Liked);
        Assert.Equal(["street"], style.Avoided);
    }

    [Fact]
    public void A_colour_they_wear_counts_only_on_an_item()
    {
        var profile = new StyleProfile { Name = "Temo", ShopsFor = ShopsFor.Men, Colours = ["Navy"] };

        Assert.Equal(0, StyleQuiz.Match(profile, Cos).Score);
        var match = StyleQuiz.Match(profile, Cos, "Merino crew neck, navy");
        Assert.Equal(1, match.Score);
        Assert.Equal("In navy, a colour they wear.", match.Reason);
    }
}
