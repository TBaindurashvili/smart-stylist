using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Wardrobe.Tests;

public class CapsuleTests
{
    private static StyleProfile Temo(Action<StyleProfile>? edit = null)
    {
        var p = new StyleProfile { Name = "Temo", ShopsFor = ShopsFor.Men };
        edit?.Invoke(p);
        return p;
    }

    private static OwnedItem Own(string slot, string? colour = null, string? name = null, long id = 0) =>
        new() { Id = id, ProfileId = 1, Slot = slot, Colour = colour, Name = name };

    [Theory]
    [InlineData("Shield Piqué Polo Shirt", "tee")]
    [InlineData("Men's Cellular Cotton V-neck T-shirt in White", "tee")]
    [InlineData("Denim Trucker Jacket", "jacket")]
    [InlineData("Down Jacket, Navy", "coat")]
    [InlineData("Merino Crew Neck Sweater", "knit")]
    [InlineData("Men's Big Logo Crewneck Short Sleeve Tee", "tee")]
    [InlineData("Crewneck Sweater, Navy", "knit")]
    [InlineData("Midweight Terry Rugby Standard Sweatshirt", "sweat")]
    [InlineData("Regular Fit Oxford Shirt", "shirt")]
    [InlineData("541 Athletic Taper Jeans", "jeans")]
    [InlineData("Flat Front Chinos", "trousers")]
    [InlineData("Iron Ranger Boots", "boots")]
    [InlineData("[S] Court | White & Navy", "sneakers")]
    [InlineData("Penny Loafers", "shoes")]
    [InlineData("Silk Slip Dress", "dress")]
    [InlineData("The Wool Overcoat | Navy", "coat")]
    [InlineData("The Newton Sweater Polo in Burgundy Birdseye Merino", "knit")]
    [InlineData("Cotton Merino Sweater Polo", "knit")]
    [InlineData("Knit polo", "knit")]
    [InlineData("Merino T-Shirt", "tee")]
    [InlineData("Knit tank", "tee")]
    public void Classifies_items_by_their_title(string title, string slot) => Assert.Equal(slot, Capsule.Classify(title)?.Key);

    [Theory]
    [InlineData("Rachel 2.0 bucket hat")]
    [InlineData("Men's Cotton Poplin Pyjama Set in Navy")]
    [InlineData("Classic Leather Shoes - Little Kids")]
    [InlineData("Gift card")]
    [InlineData("The Linen Easy Short | Trench Coat Khaki")] // the colour's name is not the item
    public void Accessories_and_unclear_items_are_not_classified(string title) => Assert.Null(Capsule.Classify(title));

    [Theory]
    [InlineData("Wool Sweater in Charcoal", "Grey")]
    [InlineData("Oxford Shirt, Light Blue", "Blue")]
    [InlineData("Chinos - Stone", "Beige")]
    [InlineData("Plain tee", null)]
    public void Reads_the_colour_from_the_title(string title, string? colour) => Assert.Equal(colour, Capsule.ColourOf(title));

    [Fact]
    public void The_plan_puts_empty_slots_first_with_a_new_neutral_colour()
    {
        var owned = new[] { Own("knit", "Navy"), Own("trousers", "Navy", "chinos"), Own("trousers", "Beige"), Own("jeans", "Blue"), Own("tee", "White"), Own("tee", "White"), Own("tee", "Black") };

        var plan = Capsule.Plan(Temo(p => p.Colours = ["Grey"]), owned);

        Assert.Equal("coat", plan.Next[0].Slot.Key); // nothing owned
        Assert.Equal("Grey", plan.Next[0].Colour);   // their own neutral first
        Assert.DoesNotContain(plan.Next, s => s.Slot.Key is "trousers" or "jeans" or "tee"); // full
        var knit = plan.Next.Single(s => s.Slot.Key == "knit");
        Assert.Equal("Grey", knit.Colour);
        Assert.Equal("You have 1 of the 2 knitwear a week of outfits needs.", knit.Why);
        Assert.StartsWith("First a grey coat: you have no coats yet. Then ", plan.Summary);
        Assert.DoesNotContain(plan.Slots, s => s.Slot.Key is "dress" or "skirt"); // men's plan
        Assert.Matches("^Next: a grey coat, [a-z ]+, then [a-z ]+\\.$", plan.NextLine);
    }

    [Fact]
    public void A_covered_wardrobe_says_so_in_one_line()
    {
        var owned = Capsule.Slots.SelectMany(s => Enumerable.Range(0, Math.Max(s.Men, s.Women)).Select(_ => Own(s.Key))).ToList();

        var plan = Capsule.Plan(Temo(), owned);

        Assert.Empty(plan.Next);
        Assert.Equal("Your wardrobe is covered. Only a real low on something you love is worth it.", plan.NextLine);
    }

    [Fact]
    public void Never_takes_a_slot_out_but_a_longer_no_go_phrase_does_not()
    {
        var plan = Capsule.Plan(Temo(p => p.NoGo = ["boots", "skinny jeans"]), []);

        Assert.Null(plan.For("boots"));
        Assert.NotNull(plan.For("jeans"));
    }

    [Fact]
    public void A_deal_that_fills_a_gap_says_what_it_goes_with()
    {
        var owned = new[] { Own("trousers", "Navy", "chinos", id: 1) };
        var profile = Temo();
        var plan = Capsule.Plan(profile, owned);

        var advice = Capsule.ForItem(profile, owned, plan, "Merino Crew Neck Sweater, Grey");

        Assert.True(advice.FillsGap);
        Assert.Equal("your navy chinos", advice.GoesWith);
        Assert.Equal("Fills a gap: you have no knitwear yet, and it goes with your navy chinos.", advice.Line);
    }

    [Fact]
    public void A_deal_for_a_full_slot_says_skip_unless_it_replaces_one()
    {
        var owned = new[] { Own("shirt"), Own("shirt"), Own("shirt") };
        var profile = Temo();

        var advice = Capsule.ForItem(profile, owned, Capsule.Plan(profile, owned), "Regular Fit Oxford Shirt");

        Assert.True(advice.Skip);
        Assert.Equal("You already have 3 shirts: skip it unless it replaces one.", advice.Line);
    }

    [Fact]
    public void Two_loud_colours_do_not_go_together()
    {
        var owned = new[] { Own("trousers", "Red", "trousers", id: 1) };
        var profile = Temo();

        var advice = Capsule.ForItem(profile, owned, Capsule.Plan(profile, owned), "Linen Shirt in Pink");

        Assert.Null(advice.GoesWith);
        Assert.Equal("Fills a gap: you have no shirts yet.", advice.Line);
    }

    [Theory]
    [InlineData("jeans", "Navy", "a pair of navy jeans", "Navy jeans")]
    [InlineData("coat", "Olive", "an olive coat", "Olive coat")]
    [InlineData("boots", null, "a pair of boots", "Boots")]
    [InlineData("knit", null, "a knit", "Knitwear")]
    public void Plan_step_reads_well_in_sentences_and_headings(string slot, string? colour, string what, string title)
    {
        var step = new PlanStep(Capsule.Find(slot)!, colour, "");

        Assert.Equal(what, step.What);
        Assert.Equal(title, step.Title);
    }
}
