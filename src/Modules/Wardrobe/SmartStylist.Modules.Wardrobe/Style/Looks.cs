using SmartStylist.Modules.Wardrobe.Domain;

namespace SmartStylist.Modules.Wardrobe.Style;

/// <summary>Anything the quiz can read style words from: a catalogue brand or an outfit photo.</summary>
public interface IStyled
{
    IReadOnlyList<string> Styles { get; }

    IReadOnlyList<string> Categories { get; }
}

/// <summary>
/// One outfit photo in the picture quiz. <see cref="Styles"/> and <see cref="Categories"/> are quality-catalogue words,
/// so liking a look moves the same style words as loving a brand. The photo is bundled in the web app at
/// <c>wwwroot/looks/{Key}.jpg</c> (Pexels licence, credited in THIRD-PARTY-NOTICES.md).
/// </summary>
/// <param name="Style">The style in two words, shown on the card: "Smart casual".</param>
/// <param name="Pieces">What is worn, shown on the card: "black blazer, ripped jeans".</param>
public sealed record Look(string Key, string Style, string Pieces, IReadOnlyList<string> Styles, IReadOnlyList<string> Categories, ShopsFor For, int PexelsId) : IStyled
{
    public string Photo => $"looks/{Key}.jpg";

    public bool Dresses(ShopsFor who) => who == ShopsFor.Both || For == who;
}

/// <summary>A colour a person can say they reach for. The name is matched against item titles ("Navy Oxford shirt").</summary>
public sealed record StyleColour(string Name, string Hex);

public static class Looks
{
    public static readonly IReadOnlyList<Look> All =
    [
        new("women-trench", "Classic", "beige trench coat, loafers", ["classic"], ["outerwear", "coats"], ShopsFor.Women, 9968534),
        new("women-white-shirt", "Minimal", "white shirt, wide black trousers", ["minimal"], ["shirts", "trousers"], ShopsFor.Women, 9969339),
        new("women-blazer", "Smart casual", "black blazer, ripped jeans", ["smart", "casual"], ["tailoring", "denim"], ShopsFor.Women, 7145017),
        new("women-floral-dress", "Feminine", "floral summer dress", ["feminine"], ["dresses"], ShopsFor.Women, 1564114),
        new("women-leggings", "Sporty", "leggings, cropped tee, white sneakers", ["sport", "athleisure"], ["activewear", "sneakers"], ShopsFor.Women, 16783617),
        new("women-hoodie", "Relaxed", "grey hoodie and joggers", ["athleisure", "comfort"], ["sweatshirts"], ShopsFor.Women, 6311663),
        new("women-print-jacket", "Street", "printed jacket, wide black jeans", ["street", "modern"], ["jackets", "denim"], ShopsFor.Women, 15991060),
        new("women-knit", "Casual", "cream knit, blue jeans", ["casual"], ["knitwear", "denim"], ShopsFor.Women, 7458612),
        new("women-puffer", "Outdoor", "puffer jacket over a white knit", ["outdoor"], ["outerwear", "down"], ShopsFor.Women, 41316238),
        new("women-blouse", "Modern", "white blouse, leather trousers", ["modern", "minimal"], ["blouses", "leather"], ShopsFor.Women, 8030665),
        new("women-trench-jeans", "French casual", "trench coat, grey vest, jeans", ["french", "classic", "casual"], ["outerwear", "denim"], ShopsFor.Women, 18904225),

        new("men-camel-coat", "Classic", "camel overcoat, Chelsea boots", ["classic"], ["outerwear", "coats", "boots"], ShopsFor.Men, 7904116),
        new("men-three-piece", "Tailored", "grey three-piece suit, flat cap", ["tailoring", "heritage", "british"], ["suits"], ShopsFor.Men, 28317878),
        new("men-roll-neck", "Minimal", "black roll-neck, black trousers", ["minimal"], ["knitwear", "trousers"], ShopsFor.Men, 29608622),
        new("men-white-coat", "Modern", "white overcoat, white sneakers", ["modern", "minimal"], ["outerwear", "sneakers"], ShopsFor.Men, 11585501),
        new("men-hoodie-cargo", "Street", "white hoodie, cargo trousers", ["street"], ["sweatshirts", "trousers"], ShopsFor.Men, 19392459),
        new("men-blue-hoodie", "Sporty", "blue hoodie, black joggers, sneakers", ["sport", "athleisure"], ["sweatshirts", "activewear"], ShopsFor.Men, 8960030),
        new("men-white-tee", "Casual", "white tee, black jeans, high-tops", ["casual"], ["tees", "denim", "basics"], ShopsFor.Men, 8217535),
        new("men-denim-jacket", "Rugged", "denim jacket, black tee, jeans", ["rugged", "workwear"], ["denim", "jackets"], ShopsFor.Men, 9320245),
        new("men-shell-jacket", "Outdoor", "red shell jacket for the hills", ["outdoor", "technical"], ["outerwear", "technical"], ShopsFor.Men, 19711650),
        new("men-polo", "Preppy", "blue polo, white trousers", ["preppy", "smart casual"], ["polos", "chinos"], ShopsFor.Men, 27385944),
        new("men-suit-jacket", "Smart", "light grey jacket, shirt and tie", ["smart", "tailoring"], ["tailoring", "shirts"], ShopsFor.Men, 5856084),
    ];

    public static readonly IReadOnlyList<StyleColour> Colours =
    [
        new("Navy", "#263450"), new("Black", "#1E1E1E"), new("White", "#F5F5F3"), new("Grey", "#8A8D90"),
        new("Beige", "#D8C7A8"), new("Brown", "#7A5236"), new("Olive", "#6B7350"), new("Green", "#2F5D46"),
        new("Blue", "#4F73A8"), new("Burgundy", "#6E2433"), new("Pink", "#E3A9B4"), new("Red", "#B23A30"),
    ];

    public static Look? Find(string key) => All.FirstOrDefault(l => l.Key == key);

    /// <summary>The looks shown to a person: theirs first, women's and men's taking turns for "both".</summary>
    public static IReadOnlyList<Look> For(ShopsFor who)
    {
        if (who != ShopsFor.Both)
        {
            return All.Where(l => l.For == who).ToList();
        }

        var women = All.Where(l => l.For == ShopsFor.Women).ToList();
        var men = All.Where(l => l.For == ShopsFor.Men).ToList();
        return women.Zip(men, (w, m) => new[] { w, m }).SelectMany(pair => pair).ToList();
    }
}
