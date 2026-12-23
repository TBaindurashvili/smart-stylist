using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartStylist.Modules.Catalog;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Picks.Domain;
using SmartStylist.Modules.Picks.Persistence;
using SmartStylist.Modules.Picks.Telegram;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks;

/// <summary>A deal on a quality brand, judged for one person.</summary>
/// <param name="Wardrobe">What it means for their wardrobe plan.</param>
/// <param name="Why">One plain line: price, size, and how it fits their wardrobe (<see cref="PickAdvice.Why"/>).</param>
/// <param name="GapRank">Its place in the wardrobe plan when it fills a gap, for <see cref="PickOrder"/>; the plan works with no items owned.</param>
/// <param name="LovedBrand">Their brand, from their style profile (<see cref="PickOrder"/>).</param>
/// <param name="Kind">The kind of item, from <see cref="Wardrobe.Style.ItemKinds"/>; null when unknown (<see cref="PickOrder"/>).</param>
public sealed record Pick(DealRow Deal, string Brand, StyleMatch Style, SizeAdvice Size, PickJudgement Judgement, ItemAdvice? Wardrobe = null, string Why = "", SizeFit Fit = SizeFit.Available,
    int? GapRank = null, bool LovedBrand = false, string? Kind = null)
{
    /// <summary>Keeps the order but skips an item once its brand has <paramref name="perBrand"/> places, or its name was already taken.</summary>
    public static IEnumerable<T> Varied<T>(IEnumerable<T> ordered, Func<T, string> brand, int perBrand, Func<T, string>? name = null)
    {
        var perBrandSeen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in ordered)
        {
            var key = brand(item);
            var count = perBrandSeen.GetValueOrDefault(key);
            if (count >= perBrand || (name is not null && !names.Add(name(item))))
            {
                continue;
            }

            perBrandSeen[key] = count + 1;
            yield return item;
        }
    }
}

/// <summary>A deal good enough to show anyone, with the catalogue's brand name.</summary>
public sealed record BestDeal(DealRow Deal, string Brand);

/// <summary>Which Today page a visitor sees.</summary>
public enum TodayState
{
    /// <summary>No style profile yet: what Wearworth does, the quiz, and today's best deals.</summary>
    Welcome,

    /// <summary>A profile, but nothing passed price, style and size today: say so, then today's best deals.</summary>
    NoMatches,

    /// <summary>At least one pick to tell.</summary>
    Picks,
}

/// <summary>Everything the Today page shows. <see cref="BestDeals"/> is empty when there are picks.</summary>
/// <param name="Plan">The person's wardrobe plan; null for a visitor. <see cref="Owned"/> = 0 means the plan is a guess.</param>
/// <param name="Watching">
/// Only when there are no best deals: items the shops have marked down today that are still too new to judge, so an
/// empty page still shows real clothes, plainly labelled as not yet a verdict.
/// </param>
public sealed record TodayView(TodayState State, IReadOnlyList<Pick> Picks, IReadOnlyList<BestDeal> BestDeals, WardrobePlan? Plan = null, int Owned = 0,
    IReadOnlyList<BestDeal>? Watching = null);

/// <summary>What a person sees on Deals: quality-brand deals only, sorted into the tabs their size fit allows.</summary>
public static class PersonDeals
{
    /// <summary>The deals for one person: only those with advice, so a brand off the quality list never reaches them.</summary>
    public static IEnumerable<DealRow> Rows(IReadOnlyDictionary<long, Pick> advice, IEnumerable<DealRow> rows) =>
        rows.Where(r => advice.TryGetValue(r.ProductId, out var pick) && !pick.Style.Excluded).Select(r => advice[r.ProductId].Deal);

    /// <summary>A real low, in stock, in a size they can buy.</summary>
    public static bool BuyNow(Pick pick) =>
        pick.Deal.Assessment.Verdict == DealVerdict.BuyNow && pick.Fit == SizeFit.Available && pick.Deal.InStock == true;

    /// <summary>A real low, but the size or the stock is not confirmed.</summary>
    public static bool CheckSize(Pick pick) =>
        pick.Deal.Assessment.Verdict == DealVerdict.BuyNow && (pick.Fit == SizeFit.Unknown || pick.Deal.InStock != true);

    /// <summary>What "Check before buying" is missing: "size", "stock" or "size and stock". Null when both are known.</summary>
    public static string? WhatIsUnknown(Pick pick)
    {
        var size = pick.Fit == SizeFit.Unknown;
        var stock = pick.Deal.InStock != true;
        return size && stock ? "size and stock" : size ? "size" : stock ? "stock" : null;
    }
}

/// <summary>What the daily run did for one person.</summary>
public sealed record PicksSent(string Person, int Told, int AlreadyTold, string? Error = null);

/// <summary>
/// Smart picks: every fresh deal on a quality-catalogue brand, judged for a person by <see cref="PickRule"/>, and the
/// daily run that tells each linked person about new ones. No pick, no message.
/// </summary>
public sealed class DailyPicks(
    DealsReport deals,
    QualityCatalogue catalogue,
    StyleProfiles profiles,
    FitAdvisor fit,
    OwnedItems wardrobe,
    Reactions reactions,
    PicksDbContext db,
    TelegramBot telegram,
    TimeProvider time,
    ILogger<DailyPicks> logger)
{
    /// <summary>Only prices seen this recently become picks; an older sale may have ended.</summary>
    public const int FreshDays = 3;

    /// <summary>How many of today's best deals the Today page shows when it has no picks.</summary>
    public const int BestDealsShown = 6;

    /// <summary>No brand fills more than this many places in a short list: six socks from one shop is not a choice.</summary>
    public const int MaxPerBrand = 2;

    /// <summary>Every fresh deal judged for one person: picks to tell first, best score first.</summary>
    public async Task<IReadOnlyList<Pick>> PreviewAsync(long profileId, CancellationToken cancellationToken) =>
        await profiles.GetAsync(profileId, cancellationToken) is { } profile
            ? await JudgeAsync(profile, await FreshVariantsAsync(cancellationToken), cancellationToken)
            : [];

    /// <summary>The Today page for a person, or for a visitor with no profile yet (<paramref name="profileId"/> null).</summary>
    public async Task<TodayView> TodayAsync(long? profileId, CancellationToken cancellationToken)
    {
        var fresh = await FreshVariantsAsync(cancellationToken);
        var visitor = DealsReport.BestPerProduct(fresh);
        var profile = profileId is { } id ? await profiles.GetAsync(id, cancellationToken) : null;
        if (profile is null)
        {
            return WithWatching(new TodayView(TodayState.Welcome, [], BestDeals(visitor)), visitor);
        }

        var picks = await JudgeAsync(profile, fresh, cancellationToken);
        var owned = await wardrobe.ListAsync(profile.Id, cancellationToken);
        var plan = Capsule.Plan(profile, owned);
        return picks.Any(p => p.Judgement.Tell)
            ? new TodayView(TodayState.Picks, picks, [], plan, owned.Count)
            // Still-learning items too must be theirs: no dresses for a man, nothing they said never to.
            : WithWatching(new TodayView(TodayState.NoMatches, picks, BestDeals(visitor), plan, owned.Count),
                picks.Where(p => !p.Style.Excluded).Select(p => p.Deal).ToList());
    }

    /// <summary>The one-line "why" for each deal, for one person: the Deals page's cards when a person is picked.</summary>
    /// <param name="variants">Every judged variant (<see cref="DealsReport.VariantsAsync"/>), so the person's size is chosen from all of them.</param>
    public async Task<IReadOnlyDictionary<long, Pick>> AdviseAsync(long profileId, IReadOnlyList<DealRow> variants, CancellationToken cancellationToken) =>
        await profiles.GetAsync(profileId, cancellationToken) is { } profile
            ? (await JudgeAsync(profile, variants, cancellationToken)).ToDictionary(p => p.Deal.ProductId)
            : new Dictionary<long, Pick>();

    /// <summary>Whether a product is on the quality catalogue: those are judged per person, and hidden when no size fits.</summary>
    public bool IsOnCatalogue(DealRow deal) => catalogue.FindBrand(deal.Brand, deal.Title) is not null;

    /// <summary>
    /// Whether a deal is for women or for men (the Deals page's switch for a visitor): its brand must dress them, and
    /// its title and address must not say it is for the other sex.
    /// </summary>
    public bool IsFor(DealRow deal, ShopsFor who) =>
        (catalogue.FindBrand(deal.Brand, deal.Title) is not { } brand || BrandCards.Of(brand).Dresses(who))
        && StyleQuiz.ForThem(who, $"{deal.Title} {UrlWords(deal.Url)}");

    /// <summary>The daily run: link new Telegram chats, then message each linked person the picks not told before.</summary>
    public async Task<IReadOnlyList<PicksSent>> SendAsync(CancellationToken cancellationToken)
    {
        try
        {
            await telegram.SyncLinksAsync(cancellationToken);
        }
        catch (Exception ex) when (TelegramBot.IsFailure(ex))
        {
            // New links wait for tomorrow; people already linked still get today's picks.
            logger.LogWarning("Telegram links not read: {Error}", ex.Message);
        }

        var subscribers = await db.Subscribers.AsNoTracking().Where(s => s.TelegramChatId != null).ToListAsync(cancellationToken);
        if (subscribers.Count == 0)
        {
            return [];
        }

        var fresh = await FreshVariantsAsync(cancellationToken);
        var today = Today();
        var results = new List<PicksSent>();
        foreach (var subscriber in subscribers)
        {
            if (await profiles.GetAsync(subscriber.ProfileId, cancellationToken) is not { } profile)
            {
                continue;
            }

            var told = (await JudgeAsync(profile, fresh, cancellationToken)).Where(p => p.Judgement.Tell).ToList();
            var before = await db.SentPicks.AsNoTracking().Where(s => s.ProfileId == profile.Id).ToListAsync(cancellationToken);
            // Told again only when it got cheaper than when we last said "buy now".
            var news = told.Where(p => !before.Any(s => s.ProductId == p.Deal.ProductId && s.Currency == p.Deal.Currency && s.Price <= p.Deal.Price)).ToList();
            if (news.Count == 0)
            {
                results.Add(new PicksSent(profile.Name, 0, told.Count));
                continue;
            }

            var chat = subscriber.TelegramChatId!.Value;
            var sent = new List<Pick>();
            string? error = null;
            try
            {
                await telegram.SendAsync(chat, PickMessage.Intro(profile.Name, news.Count), cancellationToken);
                foreach (var pick in news.Take(PickMessage.MaxPerDay))
                {
                    await telegram.SendPickAsync(chat, PickMessage.Caption(pick), pick.Deal.ImageUrl, pick.Deal.Url, cancellationToken);
                    sent.Add(pick);
                }
            }
            catch (Exception ex) when (TelegramBot.IsFailure(ex))
            {
                logger.LogWarning("Picks for {Person} not all sent ({Sent} of {Count}): {Error}", profile.Name, sent.Count, news.Count, ex.Message);
                error = ex.Message;
            }

            // Only what reached them counts as told; the rest are tried again tomorrow.
            db.SentPicks.AddRange(sent.Select(p => new SentPick
            {
                ProfileId = profile.Id, ProductId = p.Deal.ProductId, VariantKey = p.Deal.VariantKey.Truncate(200), Title = p.Deal.Title.Truncate(500), Url = p.Deal.Url.Truncate(2000),
                Price = p.Deal.Price, Currency = p.Deal.Currency, Score = p.Judgement.Score, SentOn = today,
            }));
            await db.SaveChangesAsync(cancellationToken);
            results.Add(new PicksSent(profile.Name, sent.Count, told.Count - news.Count, error));
        }

        return results;
    }

    /// <summary>
    /// Each product judged for one person in their own size: the variant that fits them best (see <see cref="SizedDeals"/>).
    /// A size they cannot be sure of is shown but never told as a pick.
    /// </summary>
    private async Task<IReadOnlyList<Pick>> JudgeAsync(StyleProfile profile, IReadOnlyList<DealRow> variants, CancellationToken cancellationToken)
    {
        var sizeFor = await fit.ForPersonAsync(profile.Id, cancellationToken);
        var owned = await wardrobe.ListAsync(profile.Id, cancellationToken);
        var plan = Capsule.Plan(profile, owned);
        var taps = await reactions.ListAsync(profile.Id, cancellationToken);
        var picks = new List<Pick>();
        foreach (var product in variants.GroupBy(v => v.ProductId))
        {
            var first = product.First();
            // Quality first: only brands in the quality catalogue are ever suggested.
            if (catalogue.FindBrand(first.Brand, first.Title) is not { } brand)
            {
                continue;
            }

            // The shop's product type first, then the vendor ("Men's Boots" + "[S] Hero" is a boot), then the title.
            var kind = ItemKinds.Choose(first.ProductType, QualityCatalogue.VendorKindText(brand, first.Brand), QualityCatalogue.TitleKindText(brand, first.Title));
            var size = kind is null ? SizeAdvice.Unknown(brand.Name) : sizeFor(brand.Name, kind);
            if (SizedDeals.Choose(product, size.Size) is not { } sized)
            {
                continue;
            }

            var deal = sized.Deal;
            // The address often says what the title does not: /womens/, mens-merino-..., LQU (Barbour ladies) does not.
            var style = Taste.Adjust(StyleQuiz.Match(profile, BrandCards.Of(brand), $"{deal.Title} {UrlWords(deal.Url)}"), taps, brand.Name, deal.ProductId);
            var advice = owned.Count > 0 ? Capsule.ForItem(profile, owned, plan, kind) : null;
            var judgement = PickRule.Judge(deal.Assessment, deal.Price, style, size, advice);
            if (judgement.Tell && (sized.Fit == SizeFit.Unknown || sized.Deal.InStock != true))
            {
                judgement = judgement with { Tell = false, HeldBack = "Check before buying: size or stock is not confirmed." };
            }

            // The order uses the plan even with nothing owned; the verdict above does not (it needs their wardrobe).
            var gap = advice ?? Capsule.ForItem(profile, owned, plan, kind);
            var gapRank = gap.FillsGap ? plan.Next.ToList().FindIndex(s => s.Slot.Key == gap.Slot!.Key) : -1;
            picks.Add(new Pick(deal, brand.Name, style, size, judgement, advice, PickAdvice.Why(deal, size, advice), sized.Fit,
                GapRank: gapRank < 0 ? null : gapRank, LovedBrand: profile.LovedBrands.Contains(brand.Name, StringComparer.OrdinalIgnoreCase), Kind: kind));
        }

        var today = GeorgiaToday();
        return [.. PickOrder.Arrange(picks.Where(p => p.Judgement.Tell), today, Facts), .. PickOrder.Arrange(picks.Where(p => !p.Judgement.Tell), today, Facts)];

        static OrderFacts Facts(Pick p) => new(p.Brand, p.Deal.Title, p.Deal.ProductId, p.GapRank, p.LovedBrand, p.Judgement.Score, p.Deal.Assessment.RealDiscount, p.Kind);
    }

    /// <summary>
    /// Today's best real deals for anyone: a "buy now" that was read twice, judged on the app's own price history
    /// (not outside evidence), on a quality-catalogue brand. Ones with a photo first, then the biggest saving against
    /// the usual price, at most <see cref="MaxPerBrand"/> per brand.
    /// </summary>
    private List<BestDeal> BestDeals(IReadOnlyList<DealRow> fresh) => Varied(OnCatalogue(fresh
        .Where(d => d.Assessment is { Verdict: DealVerdict.BuyNow, LowConfidence: false }))
        .OrderByDescending(b => !string.IsNullOrWhiteSpace(b.Deal.ImageUrl))
        .ThenByDescending(b => b.Deal.Assessment.RealDiscount ?? 0), MaxPerBrand);

    /// <summary>
    /// With no best deal to show, items the shops marked down today that are still too new to judge, with a photo,
    /// one per brand. Never called a deal: the page labels them "Still learning". For a person, <paramref name="fresh"/>
    /// holds only what their style allows.
    /// </summary>
    private TodayView WithWatching(TodayView view, IReadOnlyList<DealRow> fresh) => view.BestDeals.Count > 0 ? view : view with
    {
        Watching = Varied(OnCatalogue(fresh.Where(d => d.Assessment.Verdict == DealVerdict.StillLearning && d.ListPrice > d.Price
                && !string.IsNullOrWhiteSpace(d.ImageUrl)))
            .OrderByDescending(b => b.Deal.ObservedOn)
            .ThenBy(b => b.Brand, StringComparer.Ordinal), 1),
    };

    private IEnumerable<BestDeal> OnCatalogue(IEnumerable<DealRow> rows) => rows
        .Select(d => catalogue.FindBrand(d.Brand, d.Title) is { } brand ? new BestDeal(d, brand.Name) : null)
        .OfType<BestDeal>();

    /// <summary>The first <see cref="BestDealsShown"/> in order, skipping a brand once it has <paramref name="perBrand"/> places.</summary>
    private static List<BestDeal> Varied(IEnumerable<BestDeal> ordered, int perBrand) =>
        Pick.Varied(ordered, b => b.Brand, perBrand).Take(BestDealsShown).ToList();

    private async Task<IReadOnlyList<DealRow>> FreshVariantsAsync(CancellationToken cancellationToken)
    {
        var since = Today().AddDays(-FreshDays);
        return (await deals.VariantsAsync(cancellationToken)).Where(d => d.ObservedOn >= since).ToList();
    }

    private static string UrlWords(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath.Replace('-', ' ').Replace('/', ' ').Replace('_', ' ') : "";

    private DateOnly Today() => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

    /// <summary>The date in Georgia (UTC+4 all year, no daylight saving), which decides what is in season.</summary>
    public DateOnly GeorgiaToday() => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime.AddHours(4));
}
