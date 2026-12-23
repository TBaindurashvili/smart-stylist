using SmartStylist.Modules.Wardrobe.Domain;

namespace SmartStylist.Modules.Wardrobe.Style;

public enum SlotGroup
{
    Outer,
    Top,
    Bottom,
    Dress,
    Shoes,
}

/// <summary>One kind of item in a working wardrobe, and how many of it a week of outfits needs.</summary>
/// <param name="Name">Plural, for lists: "Knitwear", "Shirts".</param>
/// <param name="One">Singular, for sentences: "knit", "pair of jeans".</param>
/// <param name="Words">Title words that mean this slot, singular ("trouser" also finds "trousers").</param>
/// <param name="Layer">A layer worn over others, where a neutral colour matters most.</param>
public sealed record Slot(string Key, string Name, string One, IReadOnlyList<string> Words, SlotGroup Group, int Men, int Women, bool Layer = false);

/// <summary>How full one slot of a person's wardrobe is.</summary>
public sealed record SlotState(Slot Slot, int Have, int Target, IReadOnlyList<string> Colours)
{
    public bool Full => Have >= Target;
}

/// <summary>A next buy: the slot, a colour that would be new for them, and why, in one sentence.</summary>
public sealed record PlanStep(Slot Slot, string? Colour, string Why)
{
    /// <summary>For sentences: "a pair of navy jeans", "an olive coat", "a pair of boots".</summary>
    public string What
    {
        get
        {
            const string pair = "pair of ";
            if (Colour is null)
            {
                return Article(Slot.One);
            }

            var colour = Colour.ToLowerInvariant();
            return Slot.One.StartsWith(pair, StringComparison.Ordinal)
                ? $"a {pair}{colour} {Slot.One[pair.Length..]}"
                : Article($"{colour} {Slot.One}");
        }
    }

    /// <summary>For headings: "Navy coat", "Navy jeans", "Boots".</summary>
    public string Title => Colour is null
        ? Slot.Name
        : $"{Colour} {Slot.One.Replace("pair of ", "", StringComparison.Ordinal)}";

    private static string Article(string noun) => ("aeiou".Contains(noun[0]) ? "an " : "a ") + noun;
}

public sealed record WardrobePlan(IReadOnlyList<SlotState> Slots, IReadOnlyList<PlanStep> Next)
{
    public SlotState? For(string slotKey) => Slots.FirstOrDefault(s => s.Slot.Key == slotKey);

    /// <summary>"First a grey knit (you have no knitwear yet), then boots, then a coat." Empty when nothing is missing.</summary>
    public string Summary
    {
        get
        {
            if (Next.Count == 0)
            {
                return "Every slot of a working wardrobe is covered. Only a real low on something you love is worth buying now.";
            }

            var first = $"First {Next[0].What}: {Lower(Next[0].Why)}";
            var then = Next.Skip(1).Take(2).Select(s => s.What).ToList();
            return then.Count == 0 ? first : $"{first.TrimEnd('.')}. Then {string.Join(", then ", then)}.";
        }
    }

    /// <summary>My wardrobe's one line: "Next: a grey coat, a navy knit, then a pair of boots.", or that all is covered.</summary>
    public string NextLine
    {
        get
        {
            if (Next.Count == 0)
            {
                return "Your wardrobe is covered. Only a real low on something you love is worth it.";
            }

            var what = Next.Take(3).Select(s => s.What).ToList();
            return what.Count == 1 ? $"Next: {what[0]}." : $"Next: {string.Join(", ", what[..^1])}, then {what[^1]}.";
        }
    }

    private static string Lower(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..];
}

/// <summary>What a deal means for a person's wardrobe, with one line to show under it.</summary>
/// <param name="FillsGap">It fills a slot that has fewer items than a week needs.</param>
/// <param name="Skip">The slot is already full: skip unless it replaces something.</param>
/// <param name="GoesWith">"your navy chinos", when something they own goes with it.</param>
/// <param name="Gap">"you have no knitwear yet", when it fills a gap.</param>
public sealed record ItemAdvice(Slot? Slot, string? Colour, bool FillsGap, bool Skip, string? GoesWith, string Line, string? Gap = null);

/// <summary>
/// A working wardrobe ("capsule") as slots, the plan towards it from what a person owns, and what a deal means for it.
/// Pure functions: the counts are a stylist's rule of thumb for a week of outfits, not data, and the pages say so.
/// </summary>
public static class Capsule
{
    /// <summary>In buying order: the pieces most outfits are built on first.</summary>
    public static readonly IReadOnlyList<Slot> Slots =
    [
        new("coat", "Coats", "coat", ["coat", "overcoat", "parka", "trench", "puffer", "peacoat", "down jacket"], SlotGroup.Outer, 1, 1, Layer: true),
        new("knit", "Knitwear", "knit", ["sweater", "jumper", "knit", "knitted", "cardigan", "merino", "cashmere", "rollneck", "roll neck", "turtleneck", "crewneck", "quarter zip"], SlotGroup.Top, 2, 2, Layer: true),
        new("trousers", "Trousers", "pair of trousers", ["trouser", "chino", "pant", "slack"], SlotGroup.Bottom, 2, 2),
        new("jeans", "Jeans", "pair of jeans", ["jean", "denim"], SlotGroup.Bottom, 1, 1),
        new("shirt", "Shirts", "shirt", ["shirt", "oxford", "flannel", "blouse"], SlotGroup.Top, 3, 2),
        new("tee", "Tees and polos", "tee", ["t shirt", "tshirt", "tee", "polo", "henley", "tank"], SlotGroup.Top, 3, 3),
        new("boots", "Boots", "pair of boots", ["boot", "chelsea"], SlotGroup.Shoes, 1, 1),
        new("jacket", "Jackets", "jacket", ["jacket", "blazer", "bomber", "overshirt", "gilet", "shacket", "harrington"], SlotGroup.Outer, 1, 1, Layer: true),
        new("sneakers", "Sneakers", "pair of sneakers", ["sneaker", "trainer", "runner", "court"], SlotGroup.Shoes, 1, 1),
        new("sweat", "Sweatshirts", "sweatshirt", ["hoodie", "sweatshirt", "sweat", "fleece"], SlotGroup.Top, 1, 1, Layer: true),
        new("shoes", "Smart shoes", "pair of smart shoes", ["loafer", "derby", "brogue", "moccasin", "moc", "heel", "flat", "ballet"], SlotGroup.Shoes, 1, 1),
        new("dress", "Dresses", "dress", ["dress"], SlotGroup.Dress, 0, 2),
        new("skirt", "Skirts", "skirt", ["skirt"], SlotGroup.Bottom, 0, 1),
    ];

    /// <summary>Most specific first: "denim jacket" is a jacket, "polo shirt" a tee, "down jacket" a coat. A tee before knitwear: "crewneck" is a neck, not a sweater.</summary>
    private static readonly string[] ClassifyOrder = ["dress", "skirt", "coat", "jacket", "sweat", "tee", "knit", "shirt", "jeans", "trousers", "boots", "sneakers", "shoes"];

    /// <summary>Not part of an outfit plan: never classified.</summary>
    private static readonly string[] NotClothes = ["underwear", "boxer", "brief", "pyjama", "sock", "hat", "cap", "beanie", "bag", "belt", "wallet", "cardholder", "scarf", "glove", "kid", "baby"];

    /// <summary>Colours that go with almost anything.</summary>
    public static readonly IReadOnlyList<string> Neutrals = ["Navy", "Grey", "Black", "White", "Beige", "Brown", "Olive"];

    private static readonly Dictionary<string, string> ColourWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gray"] = "Grey", ["charcoal"] = "Grey", ["heather"] = "Grey", ["marl"] = "Grey", ["slate"] = "Grey",
        ["cream"] = "Beige", ["ecru"] = "Beige", ["stone"] = "Beige", ["sand"] = "Beige", ["khaki"] = "Beige", ["oatmeal"] = "Beige", ["camel"] = "Brown",
        ["tan"] = "Brown", ["tobacco"] = "Brown", ["chocolate"] = "Brown", ["cognac"] = "Brown", ["indigo"] = "Navy", ["midnight"] = "Navy", ["ink"] = "Navy",
        ["army"] = "Olive", ["forest"] = "Green", ["bottle"] = "Green", ["sage"] = "Green", ["wine"] = "Burgundy", ["oxblood"] = "Burgundy", ["maroon"] = "Burgundy",
        ["sky"] = "Blue",
    };

    public static Slot? Find(string key) => Slots.FirstOrDefault(s => s.Key == key);

    /// <summary>The slot an item belongs to, from its title; null for accessories and anything unclear.</summary>
    public static Slot? Classify(string? title)
    {
        // "The Linen Easy Short | Trench Coat Khaki": after a bar comes the colour, whose name can be a kind of item.
        var words = Tokens(title?.Split(" | ")[0]);
        if (words.Length == 0 || NotClothes.Any(n => Has(words, n)))
        {
            return null;
        }

        // A polo knitted from yarn is knitwear ("Sweater Polo", "Knit polo"); a knit tank or a plain polo is a tee.
        if (Has(words, "polo") && (Has(words, "sweater") || Has(words, "knit")))
        {
            return Find("knit");
        }

        return ClassifyOrder.Select(k => Find(k)!).FirstOrDefault(s => s.Words.Any(w => Has(words, w)));
    }

    /// <summary>The first colour an item's title names, as one of <see cref="Looks.Colours"/>.</summary>
    public static string? ColourOf(string? title)
    {
        foreach (var word in Tokens(title))
        {
            if (Looks.Colours.FirstOrDefault(c => c.Name.Equals(word, StringComparison.OrdinalIgnoreCase)) is { } colour)
            {
                return colour.Name;
            }

            if (ColourWords.TryGetValue(word, out var name))
            {
                return name;
            }
        }

        return null;
    }

    public static WardrobePlan Plan(StyleProfile profile, IReadOnlyList<OwnedItem> owned)
    {
        var states = Slots
            .Select(slot => (Slot: slot, Target: Target(slot, profile.ShopsFor)))
            .Where(s => s.Target > 0 && !RuledOut(profile, s.Slot))
            .Select(s =>
            {
                var mine = owned.Where(o => o.Slot == s.Slot.Key).ToList();
                return new SlotState(s.Slot, mine.Count, s.Target, mine.Select(o => o.Colour).OfType<string>().Distinct().ToList());
            })
            .ToList();

        var next = states.Where(s => s.Have == 0).Concat(states.Where(s => s.Have > 0 && !s.Full))
            .Select(s => new PlanStep(s.Slot, NewColour(profile, s), s.Have == 0
                ? $"You have no {s.Slot.Name.ToLowerInvariant()} yet."
                : $"You have {s.Have} of the {s.Target} {s.Slot.Name.ToLowerInvariant()} a week of outfits needs."))
            .ToList();
        return new WardrobePlan(states, next);
    }

    /// <summary>What an item would mean for the person's wardrobe, in one line.</summary>
    public static ItemAdvice ForItem(StyleProfile profile, IReadOnlyList<OwnedItem> owned, WardrobePlan plan, string title)
    {
        var slot = Classify(title);
        var colour = ColourOf(title);
        if (slot is null)
        {
            return new ItemAdvice(null, colour, false, false, null, "Not a main wardrobe piece, so it isn't judged against your wardrobe.");
        }

        if (plan.For(slot.Key) is not { } state)
        {
            return new ItemAdvice(slot, colour, false, true, null, $"Not in your plan: you said no to {slot.Name.ToLowerInvariant()}.");
        }

        var goesWith = GoesWith(owned, slot, colour);
        if (state.Full)
        {
            return new ItemAdvice(slot, colour, false, true, goesWith,
                $"You already have {state.Have} {slot.Name.ToLowerInvariant()}: skip it unless it replaces one.");
        }

        var gap = state.Have == 0 ? $"fills a gap: you have no {slot.Name.ToLowerInvariant()} yet" : $"your {Ordinal(state.Have + 1)} {slot.One} of {state.Target}";
        return new ItemAdvice(slot, colour, true, false, goesWith, Capitalize(goesWith is null ? gap : $"{gap}, and it goes with {goesWith}") + ".", gap.Replace("fills a gap: ", "", StringComparison.Ordinal));
    }

    private static int Target(Slot slot, ShopsFor who) => who switch
    {
        ShopsFor.Men => slot.Men,
        ShopsFor.Women => slot.Women,
        _ => Math.Max(slot.Men, slot.Women),
    };

    /// <summary>"Never: dresses" (exactly the slot or one of its words, not "skinny jeans") takes the slot out of the plan.</summary>
    private static bool RuledOut(StyleProfile profile, Slot slot) =>
        profile.NoGo.Any(n => Tokens(n) is { Length: > 0 } no && new[] { slot.Key, slot.Name }.Concat(slot.Words).Any(w => Has(no, w) && no.Length == Tokens(w).Length));

    /// <summary>For a layer or a bottom: a neutral colour (theirs first) they don't own in that slot yet.</summary>
    private static string? NewColour(StyleProfile profile, SlotState state)
    {
        if (!state.Slot.Layer && state.Slot.Group != SlotGroup.Bottom)
        {
            return null;
        }

        var theirs = profile.Colours.Where(c => Neutrals.Contains(c, StringComparer.OrdinalIgnoreCase));
        return theirs.Concat(["Navy", "Grey", "Black", "Beige"])
            .FirstOrDefault(c => !state.Colours.Contains(c, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Something they own from the other half of an outfit, in a colour that pairs: one of the two is neutral.</summary>
    private static string? GoesWith(IReadOnlyList<OwnedItem> owned, Slot slot, string? colour)
    {
        SlotGroup[] other = slot.Group switch
        {
            SlotGroup.Top or SlotGroup.Outer => [SlotGroup.Bottom],
            SlotGroup.Bottom => [SlotGroup.Top, SlotGroup.Outer],
            SlotGroup.Shoes => [SlotGroup.Bottom, SlotGroup.Dress],
            _ => [SlotGroup.Shoes, SlotGroup.Outer],
        };
        var neutralHere = colour is null || Neutrals.Contains(colour, StringComparer.OrdinalIgnoreCase);
        var match = owned
            .Where(o => o.Colour is not null && Find(o.Slot) is { } s && other.Contains(s.Group))
            .Where(o => neutralHere || Neutrals.Contains(o.Colour!, StringComparer.OrdinalIgnoreCase))
            .Where(o => colour is null || !string.Equals(o.Colour, colour, StringComparison.OrdinalIgnoreCase) || slot.Group == SlotGroup.Shoes)
            .OrderBy(o => o.Id)
            .FirstOrDefault();
        return match is null ? null : $"your {match.Colour!.ToLowerInvariant()} {Describe(match)}";
    }

    /// <summary>"chinos", or the slot's singular without "pair of".</summary>
    public static string Describe(OwnedItem item) =>
        !string.IsNullOrWhiteSpace(item.Name) ? item.Name.Trim().ToLowerInvariant()
        : (Find(item.Slot)?.One ?? item.Slot).Replace("pair of ", "", StringComparison.Ordinal);

    private static string[] Tokens(string? text) =>
        new string((text ?? "").Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The phrase's words appear in a row; each may carry a plural "s" or "es".</summary>
    private static bool Has(string[] words, string phrase)
    {
        var parts = Tokens(phrase);
        for (var i = 0; i + parts.Length <= words.Length; i++)
        {
            if (parts.Select((p, j) => words[i + j] == p || words[i + j] == p + "s" || words[i + j] == p + "es").All(x => x))
            {
                return true;
            }
        }

        return parts.Length == 0;
    }

    private static string Ordinal(int n) => n switch { 1 => "first", 2 => "second", 3 => "third", _ => $"{n}th" };

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
