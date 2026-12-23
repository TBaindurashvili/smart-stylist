namespace SmartStylist.Modules.Picks.Tests;

public sealed class PickOrderTests
{
    private static readonly DateOnly December = new(2026, 12, 15);
    private static readonly DateOnly January = new(2026, 1, 15);
    private static readonly DateOnly July = new(2026, 7, 15);

    [Fact]
    public void A_gap_in_the_wardrobe_plan_comes_first_in_plan_order()
    {
        var plain = F("Ribbed Tee", 1, score: 90);
        var second = F("Wool Coat", 2, gap: 1);
        var first = F("Knit Jumper", 3, gap: 0);

        Assert.Equal([first, second, plain], PickOrder.Arrange([plain, second, first], December, f => f));
    }

    [Fact]
    public void A_brand_the_person_loves_comes_after_gaps_and_before_score()
    {
        var higherScore = F("Ribbed Tee", 1, brand: "Other", score: 90);
        var loved = F("Ribbed Tee", 2, brand: "Uniqlo", loved: true, score: 10);

        Assert.Equal([loved, higherScore], PickOrder.Arrange([higherScore, loved], December, f => f));
    }

    [Fact]
    public void An_out_of_season_item_moves_down_but_is_not_hidden()
    {
        var outOfSeason = F("Linen Shorts", 1, score: 50);
        var neutral = F("Navy Trousers", 2, score: 40);
        var inSeason = F("Wool Coat", 3, score: 30);

        Assert.Equal([neutral, inSeason, outOfSeason], PickOrder.Arrange([outOfSeason, neutral, inSeason], January, f => f));
    }

    [Theory]
    [InlineData("Linen Shorts", 2026, 1, true)]
    [InlineData("Wool Coat", 2026, 7, true)]
    [InlineData("Linen Shorts", 2026, 7, false)]
    [InlineData("Wool Coat", 2026, 12, false)]
    [InlineData("Navy Trousers", 2026, 1, false)]
    [InlineData("Wool Shorts", 2026, 1, false)]
    [InlineData("Wool Coat", 2026, 10, false)]
    [InlineData("Leather Boots", 2026, 7, true)]
    [InlineData("Suede Sandals", 2026, 1, true)]
    [InlineData("Wool Coats", 2026, 7, true)]
    [InlineData("Wool Sweaters", 2026, 7, true)]
    public void Season_is_read_from_the_title_on_the_georgian_calendar(string title, int year, int month, bool outOfSeason) =>
        Assert.Equal(outOfSeason, ItemSeason.OutOfSeason(title, new DateOnly(year, month, 1)));

    [Fact]
    public void Season_follows_the_kind_of_item_not_the_title()
    {
        var titleSaysSummer = F("Linen Shorts", 1, score: 50, kind: "Trench Coat");
        var neutral = F("Navy Trousers", 2, score: 40, kind: "Trousers");

        Assert.Equal([titleSaysSummer, neutral], PickOrder.Arrange([neutral, titleSaysSummer], January, f => f));
    }

    [Fact]
    public void An_unknown_kind_is_never_out_of_season()
    {
        var unknown = F("Linen Shorts", 1, score: 50, kind: null);
        var neutral = F("Navy Trousers", 2, score: 40, kind: "Trousers");

        Assert.Equal([unknown, neutral], PickOrder.Arrange([neutral, unknown], January, f => f));
    }

    [Fact]
    public void A_shop_discount_never_lifts_an_item_above_a_better_personal_match()
    {
        var bestMatch = F("Ribbed Tee", 1, score: 70, discount: 0.1m);
        var biggerCut = F("Ribbed Tee", 2, score: 60, discount: 0.5m);

        Assert.Equal([bestMatch, biggerCut], PickOrder.Arrange([biggerCut, bestMatch], December, f => f));
    }

    [Fact]
    public void No_brand_fills_more_than_two_of_the_first_twelve_while_others_are_available()
    {
        var crowded = Enumerable.Range(1, 5).Select(i => F($"Crowd Tee {i}", i, brand: "A.P.C.", score: 90)).ToList();
        var others = Enumerable.Range(1, 10).Select(i => F($"Other Tee {i}", 100 + i, brand: $"Brand {i}", score: 10)).ToList();

        var ordered = PickOrder.Arrange(crowded.Concat(others).ToList(), December, f => f);

        Assert.Equal(15, ordered.Count);
        Assert.Equal(2, ordered.Take(PickOrder.Window).Count(f => f.Brand == "A.P.C."));
        Assert.Equal(crowded.Count + others.Count, ordered.Select(f => f.ProductId).Distinct().Count());
    }

    [Fact]
    public void Colours_of_one_product_take_one_place_and_the_other_colours_stay_in_the_list()
    {
        var khaki = F("Trench Coat Khaki", 1, score: 90);
        var navy = F("Trench Coat Navy", 2, score: 85);
        var shirt = F("Oxford Shirt", 3, score: 10);

        Assert.Equal([khaki, shirt, navy], PickOrder.Arrange([navy, shirt, khaki], December, f => f));
    }

    [Fact]
    public void Colourways_named_after_a_pipe_take_one_place()
    {
        var black = F("Hero | Black Matte", 1, score: 90);
        var mustang = F("Hero | Mustang", 2, score: 85);
        var shirt = F("Oxford Shirt", 3, score: 10);

        Assert.Equal([black, shirt, mustang], PickOrder.Arrange([mustang, shirt, black], December, f => f));
    }

    [Fact]
    public void The_same_items_in_any_input_order_give_the_same_order()
    {
        var a = F("Ribbed Tee", 1, score: 50);
        var b = F("Ribbed Tee", 2, score: 50);
        var c = F("Wool Coat", 3, gap: 0, score: 20);

        var forward = PickOrder.Arrange([a, b, c], December, f => f);
        var backward = PickOrder.Arrange([c, b, a], December, f => f);

        Assert.Equal(forward, backward);
        Assert.Equal([c, a, b], forward);
    }

    [Theory]
    [InlineData("Men's Big Logo Crewneck Tee")]
    [InlineData("Large Logo Hoodie")]
    public void A_big_logo_item_moves_to_the_end_but_is_not_hidden(string logoTitle)
    {
        var logo = F(logoTitle, 1, gap: 0, loved: true, score: 95);
        var plain = F("Ribbed Tee", 2, score: 10);

        Assert.Equal([plain, logo], PickOrder.Arrange([logo, plain], December, f => f));
    }

    private static OrderFacts F(string title, long id, string brand = "Uniqlo", int? gap = null, bool loved = false, int score = 50, decimal discount = 0m, string? kind = "") =>
        new(brand, title, id, gap, loved, score, discount, kind == "" ? title : kind);
}
