using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Tests;

public class NextBuyCardsTests
{
    private static readonly StyleProfile Temo = new() { Name = "Temo", ShopsFor = ShopsFor.Men, LovedBrands = ["Sunspel"] };

    private static Pick Pick(long id, string title, bool tell, string brand = "Barbour", bool excluded = false, string? image = "https://x/p.jpg") => new(
        new DealRow(id, brand, title, brand, $"https://shop/{id}", image, "USD", 100m, 150m, new DateOnly(2026, 12, 13), PriceSource.Crawl,
            new DealAssessment(tell ? DealVerdict.BuyNow : DealVerdict.StillLearning, "", null, null, null, null, null, 30)),
        brand, new StyleMatch(1, excluded, ""), new SizeAdvice(null, FitConfidence.None, "", []), new PickJudgement(tell ? 5 : 0, tell, null));

    [Fact]
    public void A_told_pick_of_that_kind_fills_the_step()
    {
        var plan = Capsule.Plan(Temo, []);
        var cards = NextBuyCards.For(Temo, plan, [Pick(1, "Navy Wool Overcoat", tell: true)], []);

        Assert.Equal(3, cards.Count);
        Assert.Equal("coat", cards[0].Step.Slot.Key);
        Assert.Equal(1, cards[0].Deal?.Deal.ProductId);
        Assert.Null(cards[0].Watching);
        Assert.Equal("Navy coat", cards[0].Title);
    }

    [Fact]
    public void A_photo_in_another_colour_is_not_called_the_step_colour()
    {
        var cards = NextBuyCards.For(Temo, Capsule.Plan(Temo, []), [Pick(1, "Ellen Wool Sweater Vest", tell: true), Pick(2, "Black Wool Overcoat", tell: true)], []);

        Assert.Equal("Coat", cards[0].Title);   // the step is a navy coat, the photo a black one
        Assert.Equal("Knit", cards[1].Title);   // no colour named: no colour claimed
    }

    [Fact]
    public void Without_a_deal_it_shows_a_watched_item_of_that_kind_in_the_step_colour_and_their_brands_first()
    {
        var plan = Capsule.Plan(Temo, []);
        var recent = new[]
        {
            new BrandPicture("Barbour", "https://x/1.jpg", "Black Wax Coat", 11),
            new BrandPicture("Sunspel", "https://x/2.jpg", "Black Wool Coat", 12),
            new BrandPicture("Barbour", "https://x/3.jpg", "Navy Quilted Coat", 13),
        };
        var picks = new[]
        {
            Pick(2, "Navy Parka", tell: false, excluded: true), // their style rules it out
            Pick(3, "Grey Crew Neck Sweater", tell: false),
        };

        var cards = NextBuyCards.For(Temo, plan, picks, recent);

        Assert.Null(cards[0].Deal);
        Assert.Equal(13, cards[0].Watching?.ProductId); // navy (the step's colour) beats a loved brand
        Assert.Equal(3, cards.Single(c => c.Step.Slot.Key == "knit").Watching?.ProductId);
    }

    [Fact]
    public void Nothing_of_that_kind_leaves_the_card_without_a_picture()
    {
        var cards = NextBuyCards.For(Temo, Capsule.Plan(Temo, []), [], []);

        Assert.All(cards, c => Assert.True(c.Deal is null && c.Watching is null));
    }
}
