using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SmartStylist.Modules.Catalog;
using SmartStylist.Modules.Catalog.Catalogue;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Persistence;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Picks.Persistence;
using SmartStylist.Modules.Picks.Telegram;
using SmartStylist.Modules.Wardrobe.Domain;
using SmartStylist.Modules.Wardrobe.Fit;
using SmartStylist.Modules.Wardrobe.Persistence;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Modules.Picks.Tests;

/// <summary>The daily run end to end: Catalog prices + a Wardrobe profile in, one Telegram message out, once.</summary>
public sealed class DailyPicksTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 11, 25);

    private readonly SqliteConnection _catalogDb = new("DataSource=:memory:");
    private readonly SqliteConnection _wardrobeDb = new("DataSource=:memory:");
    private readonly SqliteConnection _picksDb = new("DataSource=:memory:");
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 25, 6, 30, 0, TimeSpan.Zero));
    private readonly FakeTelegram _telegram = new();

    private CatalogDbContext _catalog = null!;
    private WardrobeDbContext _wardrobe = null!;
    private PicksDbContext _picks = null!;

    public async Task InitializeAsync()
    {
        foreach (var connection in new[] { _catalogDb, _wardrobeDb, _picksDb })
        {
            connection.Open();
        }

        _catalog = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseSqlite(_catalogDb).UseSnakeCaseNamingConvention().Options);
        _wardrobe = new WardrobeDbContext(new DbContextOptionsBuilder<WardrobeDbContext>().UseSqlite(_wardrobeDb).UseSnakeCaseNamingConvention().Options);
        _picks = new PicksDbContext(new DbContextOptionsBuilder<PicksDbContext>().UseSqlite(_picksDb).UseSnakeCaseNamingConvention().Options);
        await _catalog.Database.EnsureCreatedAsync();
        await _wardrobe.Database.EnsureCreatedAsync();
        await _picks.Database.EnsureCreatedAsync();

        var shop = new Shop { Key = "uniqlo", Name = "Uniqlo", BaseUrl = "https://www.uniqlo.com/us/en/", Currency = "USD" };
        _catalog.Shops.Add(shop);
        AddProduct(shop, "Extra Fine Merino Crew Neck Sweater", "Uniqlo", usual: 49.90m, today: 29.90m);          // new low: buy now
        AddProduct(shop, "Supima Cotton Crew Neck T-Shirt", "Uniqlo", usual: 14.90m, today: 9.90m, lowEarlier: 7.90m); // was cheaper: wait
        AddProduct(shop, "Logo Hoodie", "NoName", usual: 40m, today: 10m);                                          // not a quality brand
        await _catalog.SaveChangesAsync();
        var sweaterToday = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweaterToday.InStock = true; // the shop confirms stock; tests that need unknown stock clear it
        await _catalog.SaveChangesAsync();

        _wardrobe.StyleProfiles.Add(new StyleProfile { Name = "Temo", ShopsFor = ShopsFor.Men, LikedStyles = ["minimal"], TopSize = "M" });
        await _wardrobe.SaveChangesAsync();
    }

    [Fact]
    public async Task Links_the_chat_tells_the_buy_now_pick_once_and_never_a_wait_or_unknown_brand()
    {
        var bot = Bot();
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var link = await bot.LinkAsync(profileId, CancellationToken.None);
        Assert.StartsWith("https://t.me/stylist_bot?start=", link);
        _telegram.Incoming.Add($"/start {link!.Split('=')[1]}");

        var first = await Picks(bot).SendAsync(CancellationToken.None);

        var sent = Assert.Single(first);
        Assert.Equal(1, sent.Told);
        var message = _telegram.Sent.Last();
        Assert.Contains("Extra Fine Merino", message);
        Assert.Contains("Your size: M.", message);
        Assert.Contains("Good morning Temo. 1 thing is worth buying today.", _telegram.Sent[^2]);
        Assert.DoesNotContain("Supima", message);
        Assert.DoesNotContain("Logo Hoodie", message);

        var messagesBefore = _telegram.Sent.Count;
        var second = await Picks(Bot()).SendAsync(CancellationToken.None);

        Assert.Equal(0, Assert.Single(second).Told);
        Assert.Equal(1, second[0].AlreadyTold);
        Assert.Equal(messagesBefore, _telegram.Sent.Count);
    }

    [Fact]
    public async Task A_reply_that_fails_after_stop_is_confirmed_once_and_never_blocks_the_next_runs()
    {
        var bot = Bot();
        var link = await bot.LinkAsync((await _wardrobe.StyleProfiles.SingleAsync()).Id, CancellationToken.None);
        _telegram.Incoming.Add($"/start {link!.Split('=')[1]}");
        _telegram.Incoming.Add("/stop");
        _telegram.Blocked = true;

        await Picks(bot).SendAsync(CancellationToken.None); // both replies fail
        Assert.Empty(_telegram.Incoming);                    // but the updates were confirmed

        _telegram.Blocked = false;
        _telegram.Incoming.Add($"/start {link.Split('=')[1]}");
        var next = await Picks(Bot()).SendAsync(CancellationToken.None);

        Assert.Equal(1, Assert.Single(next).Told);
    }

    [Fact]
    public async Task Preview_explains_why_the_others_are_held_back()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;

        var picks = await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None);

        Assert.Equal(2, picks.Count); // the unknown brand never reaches the rule
        Assert.True(picks[0].Judgement.Tell);
        Assert.StartsWith("Price: Wait", picks[1].Judgement.HeldBack);
    }

    [Fact]
    public async Task A_pick_says_why_in_one_line_with_size_and_what_it_goes_with()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        await new OwnedItems(_wardrobe, _time).AddAsync(profileId, "trousers", "Navy", "chinos", null, CancellationToken.None);

        var today = await Picks(Bot()).TodayAsync(profileId, CancellationToken.None);

        var pick = today.Picks.First(p => p.Judgement.Tell);
        Assert.Equal("Lowest price in 31 days, in your size M, and it goes with your navy chinos. Fills a gap: you have no knitwear yet.", pick.Why);
        Assert.Equal(1, today.Owned);
        Assert.Equal("coat", today.Plan!.Next[0].Slot.Key);
    }

    [Fact]
    public async Task A_full_wardrobe_slot_holds_the_pick_back()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var owned = new OwnedItems(_wardrobe, _time);
        await owned.AddAsync(profileId, "knit", "Navy", null, null, CancellationToken.None);
        await owned.AddAsync(profileId, "knit", "Grey", null, null, CancellationToken.None);

        var picks = await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None);

        var merino = picks.Single(p => p.Deal.Title.Contains("Merino"));
        Assert.False(merino.Judgement.Tell);
        Assert.Equal("Wardrobe: You already have 2 knitwear: skip it unless it replaces one.", merino.Judgement.HeldBack);
        Assert.StartsWith("Lowest price in 31 days, but you already have 2 knitwear", merino.Why);
    }

    [Fact]
    public async Task With_nothing_owned_the_plan_puts_gap_fills_first_and_hides_nothing()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;

        var picks = await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None);

        var tells = picks.Where(p => p.Judgement.Tell).ToList();
        Assert.Contains(tells, p => p.GapRank is not null);
        var ranks = tells.Select(p => p.GapRank ?? int.MaxValue).ToList();
        Assert.Equal(ranks.Order(), ranks);
        Assert.Contains(picks, p => p.Deal.Title.Contains("Merino"));
    }

    [Fact]
    public async Task A_boot_whose_title_does_not_say_boot_is_sized_as_shoes_from_its_vendor()
    {
        var shop = await _catalog.Shops.SingleAsync();
        var boot = new Product { Shop = shop, ExternalId = "hero", Url = "https://thursdayboots.com/products/hero-arizona-adobe", Title = "[S] Hero | Arizona Adobe", Brand = "Thursday Boots - Seconds - Men's Boots" };
        for (var day = 30; day >= 1; day--)
        {
            boot.Snapshots.Add(new PriceSnapshot { VariantKey = "44", SizeLabel = "44", ObservedOn = Today.AddDays(-day), Price = 189m, Currency = "USD" });
        }

        boot.Snapshots.Add(new PriceSnapshot { VariantKey = "44", SizeLabel = "44", ObservedOn = Today, Price = 139m, ListPrice = 189m, Currency = "USD", SeenCount = 2 });
        _catalog.Products.Add(boot);
        await _catalog.SaveChangesAsync();
        var profile = await _wardrobe.StyleProfiles.SingleAsync();
        profile.ShoeSize = "44";
        await _wardrobe.SaveChangesAsync();

        var picks = await Picks(Bot()).PreviewAsync(profile.Id, CancellationToken.None);

        var pick = picks.Single(p => p.Deal.Title.Contains("Arizona"));
        Assert.Equal("44", pick.Size.Size);
        Assert.Contains("usual shoe size", pick.Size.Reason);
    }

    [Fact]
    public async Task A_person_is_shown_only_quality_brand_deals_so_a_brand_off_the_list_never_appears()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var variants = await new DealsReport(_catalog, _time).VariantsAsync(CancellationToken.None);
        var rows = DealsReport.BestPerProduct(variants);
        var advice = await Picks(Bot()).AdviseAsync(profileId, variants, CancellationToken.None);

        var shown = PersonDeals.Rows(advice, rows).Select(r => r.Title).ToList();

        Assert.Contains(shown, t => t.Contains("Merino"));
        Assert.DoesNotContain(shown, t => t.Contains("Hoodie"));
    }

    [Fact]
    public async Task A_quality_item_with_no_size_for_them_is_check_your_size_and_never_buy_now()
    {
        var profile = await _wardrobe.StyleProfiles.SingleAsync();
        profile.TopSize = null;
        await _wardrobe.SaveChangesAsync();

        var pick = (await Picks(Bot()).PreviewAsync(profile.Id, CancellationToken.None)).Single(p => p.Deal.Title.Contains("Merino"));

        Assert.Equal(SizeFit.Unknown, pick.Fit);
        Assert.True(PersonDeals.CheckSize(pick));
        Assert.False(PersonDeals.BuyNow(pick));
    }

    [Fact]
    public async Task A_real_low_with_unknown_stock_is_check_before_buying_and_never_buy_now()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var sweater = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweater.InStock = null;
        await _catalog.SaveChangesAsync();

        var pick = (await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None)).Single(p => p.Deal.Title.Contains("Merino"));

        Assert.Null(pick.Deal.InStock);
        Assert.Equal(SizeFit.Available, pick.Fit);
        Assert.False(PersonDeals.BuyNow(pick));
        Assert.True(PersonDeals.CheckSize(pick));
        Assert.Equal("stock", PersonDeals.WhatIsUnknown(pick));
    }

    [Fact]
    public async Task A_real_low_with_confirmed_stock_and_size_is_buy_now()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var sweater = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweater.InStock = true;
        await _catalog.SaveChangesAsync();

        var pick = (await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None)).Single(p => p.Deal.Title.Contains("Merino"));

        Assert.True(PersonDeals.BuyNow(pick));
        Assert.False(PersonDeals.CheckSize(pick));
    }

    [Fact]
    public async Task A_colour_name_after_the_bar_does_not_make_the_item_a_coat()
    {
        var everlane = new Shop { Key = "everlane", Name = "Everlane", BaseUrl = "https://www.everlane.com", Currency = "USD" };
        _catalog.Shops.Add(everlane);
        AddProduct(everlane, "The Linen Easy Short | Trench Coat Khaki", "Everlane", usual: 60m, today: 40m);
        await _catalog.SaveChangesAsync();
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        await new OwnedItems(_wardrobe, _time).AddAsync(profileId, "trousers", "Navy", "chinos", null, CancellationToken.None);

        var picks = await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None);

        var linen = picks.Single(p => p.Deal.Title.StartsWith("The Linen", StringComparison.Ordinal));
        Assert.Null(linen.Wardrobe?.Slot);
    }

    [Fact]
    public async Task Not_for_me_on_a_deal_is_never_picked_again_and_tapping_again_takes_it_back()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;
        var merinoId = (await _catalog.Products.SingleAsync(p => p.Title.Contains("Merino"))).Id;
        var taps = new Reactions(_picks, _time);

        Assert.False(await taps.TapAsync(profileId, merinoId, "Uniqlo", liked: false, CancellationToken.None));
        var picks = await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None);
        Assert.Equal("You said this one is not for you.", picks.Single(p => p.Deal.ProductId == merinoId).Judgement.HeldBack);

        Assert.Null(await taps.TapAsync(profileId, merinoId, "Uniqlo", liked: false, CancellationToken.None));
        Assert.True((await Picks(Bot()).PreviewAsync(profileId, CancellationToken.None)).Single(p => p.Deal.ProductId == merinoId).Judgement.Tell);
    }

    [Fact]
    public async Task Today_without_a_profile_welcomes_and_shows_the_best_real_deals()
    {
        var today = await Picks(Bot()).TodayAsync(null, CancellationToken.None);

        Assert.Equal(TodayState.Welcome, today.State);
        Assert.Empty(today.Picks);
        var best = Assert.Single(today.BestDeals); // not the wait, not the unknown brand
        Assert.Equal("Extra Fine Merino Crew Neck Sweater", best.Deal.Title);
        Assert.Equal("Uniqlo", best.Brand);
    }

    [Fact]
    public async Task Today_with_no_match_says_so_and_shows_the_best_real_deals()
    {
        var profile = await _wardrobe.StyleProfiles.SingleAsync();
        profile.NoGo = ["sweater"]; // the only buy now is something they never want
        await _wardrobe.SaveChangesAsync();

        var today = await Picks(Bot()).TodayAsync(profile.Id, CancellationToken.None);

        Assert.Equal(TodayState.NoMatches, today.State);
        Assert.DoesNotContain(today.Picks, p => p.Judgement.Tell);
        Assert.Equal("Extra Fine Merino Crew Neck Sweater", Assert.Single(today.BestDeals).Deal.Title);
    }

    [Fact]
    public async Task Today_with_a_match_shows_the_picks_and_no_general_deals()
    {
        var profileId = (await _wardrobe.StyleProfiles.SingleAsync()).Id;

        var today = await Picks(Bot()).TodayAsync(profileId, CancellationToken.None);

        Assert.Equal(TodayState.Picks, today.State);
        Assert.Equal("Extra Fine Merino Crew Neck Sweater", today.Picks.Single(p => p.Judgement.Tell).Deal.Title);
        Assert.Empty(today.BestDeals);
    }

    [Fact]
    public async Task Best_deals_leave_out_a_price_read_only_once()
    {
        var sweater = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweater.SeenCount = 1;
        await _catalog.SaveChangesAsync();

        var today = await Picks(Bot()).TodayAsync(null, CancellationToken.None);

        Assert.Empty(today.BestDeals);
    }

    [Fact]
    public async Task With_no_verdict_yet_Today_shows_items_the_shops_marked_down_as_still_learning()
    {
        var sweater = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweater.SeenCount = 1; // no best deal today
        var shop = await _catalog.Shops.SingleAsync();
        var coat = new Product { Shop = shop, ExternalId = "coat", Url = "https://www.uniqlo.com/coat", Title = "Wool Blend Coat", Brand = "Uniqlo", ImageUrl = "https://image.uniqlo.com/coat.jpg" };
        coat.Snapshots.Add(Snapshot(Today.AddDays(-1), 99m, 149m));
        coat.Snapshots.Add(Snapshot(Today, 99m, 149m)); // two days of prices: too new to judge, but marked down at the shop
        var noPhoto = new Product { Shop = shop, ExternalId = "scarf", Url = "https://www.uniqlo.com/scarf", Title = "Heattech Scarf", Brand = "Uniqlo" };
        noPhoto.Snapshots.Add(Snapshot(Today, 9m, 19m));
        _catalog.Products.AddRange(coat, noPhoto);
        await _catalog.SaveChangesAsync();

        var today = await Picks(Bot()).TodayAsync(null, CancellationToken.None);

        Assert.Empty(today.BestDeals);
        var watched = Assert.Single(today.Watching!); // not the one without a photo: the list is there to show real clothes
        Assert.Equal("Wool Blend Coat", watched.Deal.Title);
        Assert.Equal(DealVerdict.StillLearning, watched.Deal.Assessment.Verdict);
    }

    [Fact]
    public async Task Still_learning_items_for_a_person_leave_out_what_their_style_excludes()
    {
        var sweater = await _catalog.PriceSnapshots.SingleAsync(s => s.ObservedOn == Today && s.Price == 29.90m);
        sweater.SeenCount = 1;
        var shop = await _catalog.Shops.SingleAsync();
        var dress = new Product { Shop = shop, ExternalId = "dress", Url = "https://www.uniqlo.com/dress", Title = "Linen Midi Dress", Brand = "Uniqlo", ImageUrl = "https://image.uniqlo.com/dress.jpg" };
        dress.Snapshots.Add(Snapshot(Today, 39m, 59m));
        _catalog.Products.Add(dress);
        await _catalog.SaveChangesAsync();

        var visitor = await Picks(Bot()).TodayAsync(null, CancellationToken.None);
        var man = await Picks(Bot()).TodayAsync((await _wardrobe.StyleProfiles.SingleAsync()).Id, CancellationToken.None);

        Assert.Equal("Linen Midi Dress", Assert.Single(visitor.Watching!).Deal.Title);
        Assert.Empty(man.Watching!);
    }

    [Fact]
    public async Task With_a_best_deal_Today_shows_no_still_learning_items()
    {
        var today = await Picks(Bot()).TodayAsync(null, CancellationToken.None);

        Assert.Single(today.BestDeals);
        Assert.Null(today.Watching);
    }

    [Theory]
    [InlineData("Women's Linen Shirt", "https://www.uniqlo.com/us/en/products/linen-shirt", ShopsFor.Men, false)]
    [InlineData("Linen Shirt", "https://www.uniqlo.com/us/en/women/linen-shirt", ShopsFor.Men, false)]
    [InlineData("Linen Shirt", "https://www.uniqlo.com/us/en/products/linen-shirt", ShopsFor.Men, true)]
    [InlineData("Linen Shirt", "https://www.uniqlo.com/us/en/products/linen-shirt", ShopsFor.Women, true)]
    [InlineData("Men's Linen Shirt", "https://www.uniqlo.com/us/en/products/linen-shirt", ShopsFor.Women, false)]
    public void The_women_and_men_switch_reads_the_title_and_address(string title, string url, ShopsFor who, bool shown)
    {
        var deal = new DealRow(1, "Uniqlo", title, "Uniqlo", url, null, "USD", 20m, null, Today, PriceSource.Crawl,
            new DealAssessment(DealVerdict.StillLearning, "", null, null, null, null, null, 1), "", null, null);

        Assert.Equal(shown, Picks(Bot()).IsFor(deal, who));
    }

    [Fact]
    public void A_short_list_keeps_its_order_but_no_brand_or_name_twice_over_the_cap()
    {
        string[] ordered = ["A:tee", "A:tee", "A:coat", "A:boot", "B:tee", "C:hat"];

        var varied = Pick.Varied(ordered, s => s.Split(':')[0], perBrand: 2, name: s => s).ToList();

        Assert.Equal(["A:tee", "A:coat", "B:tee", "C:hat"], varied);
    }

    [Fact]
    public async Task Buy_now_is_right_when_the_price_did_not_go_lower_within_30_days()
    {
        var products = await _catalog.Products.ToDictionaryAsync(p => p.Title, p => p.Id);
        SentPick(products["Extra Fine Merino Crew Neck Sweater"], 45m, daysAgo: 35); // stayed at 49.90: right
        SentPick(products["Supima Cotton Crew Neck T-Shirt"], 14.90m, daysAgo: 35);  // 7.90 later: wrong
        SentPick(999, 20m, daysAgo: 35);                                             // never seen again
        SentPick(products["Extra Fine Merino Crew Neck Sweater"], 29.90m, daysAgo: 0); // too new to judge
        await _picks.SaveChangesAsync();

        var outcome = await new PickOutcomes(_picks, new PriceHistoryService(_catalog), _time).SummarizeAsync(null, CancellationToken.None);

        Assert.Equal(new OutcomeSummary(4, 1, 1, 1, 1), outcome);
        Assert.StartsWith("Buy now was right 1 of 2 times", outcome.Describe());
    }

    private void SentPick(long productId, decimal price, int daysAgo) => _picks.SentPicks.Add(new Domain.SentPick
    {
        ProfileId = 1, ProductId = productId, Title = "x", Url = "x", Price = price, Currency = "USD", SentOn = Today.AddDays(-daysAgo),
    });

    private void AddProduct(Shop shop, string title, string brand, decimal usual, decimal today, decimal? lowEarlier = null)
    {
        var product = new Product { Shop = shop, ExternalId = title, Url = $"https://www.uniqlo.com/{title.Replace(' ', '-')}", Title = title, Brand = brand };
        for (var day = 30; day >= 1; day--)
        {
            var price = day is >= 5 and <= 14 && lowEarlier is { } low ? low : usual; // on sale a third of the time
            product.Snapshots.Add(Snapshot(Today.AddDays(-day), price, null));
        }

        product.Snapshots.Add(Snapshot(Today, today, usual));
        product.Snapshots[^1].SeenCount = 2; // read twice today: verified
        _catalog.Products.Add(product);
    }

    private static PriceSnapshot Snapshot(DateOnly day, decimal price, decimal? listPrice) =>
        new() { VariantKey = "", SizeLabel = "M", ObservedOn = day, Price = price, ListPrice = listPrice, Currency = "USD" };

    private TelegramBot Bot() => new(new HttpClient(_telegram),
        Options.Create(new PicksOptions { Telegram = new TelegramOptions { BotToken = "test-token", BotName = "stylist_bot" } }),
        _picks, _time, NullLogger<TelegramBot>.Instance);

    private DailyPicks Picks(TelegramBot bot)
    {
        var catalogue = new QualityCatalogue(Options.Create(new CatalogOptions
        {
            Brands =
            [
                new BrandOptions { Key = "uniqlo", Name = "Uniqlo", For = [Audience.Men, Audience.Women], Styles = ["minimal", "basics"], Categories = ["knitwear", "basics"] },
                new BrandOptions { Key = "thursdayboots", Name = "Thursday Boots", For = [Audience.Men], Styles = ["rugged"], Categories = ["boots"], Aliases = ["Thursday"] },
                new BrandOptions { Key = "everlane", Name = "Everlane", For = [Audience.Men, Audience.Women], Styles = ["minimal"], Categories = ["basics"] },
            ],
        }));
        return new DailyPicks(new DealsReport(_catalog, _time), catalogue, new StyleProfiles(_wardrobe, _time), new FitAdvisor(_wardrobe),
            new OwnedItems(_wardrobe, _time), new Reactions(_picks, _time), _picks, bot, _time, NullLogger<DailyPicks>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _catalog.DisposeAsync();
        await _wardrobe.DisposeAsync();
        await _picks.DisposeAsync();
        foreach (var connection in new[] { _catalogDb, _wardrobeDb, _picksDb })
        {
            await connection.DisposeAsync();
        }
    }

    /// <summary>The Bot API: getUpdates hands out <see cref="Incoming"/> until confirmed; sendMessage is recorded.</summary>
    private sealed class FakeTelegram : HttpMessageHandler
    {
        private long _nextUpdate = 1;

        public List<string> Incoming { get; } = [];

        public List<string> Sent { get; } = [];

        /// <summary>Telegram refuses every sendMessage, as when the person blocked the bot.</summary>
        public bool Blocked { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement;
            object? result = null;
            if (request.RequestUri!.AbsolutePath.EndsWith("/getUpdates", StringComparison.Ordinal))
            {
                if (body.TryGetProperty("offset", out _))
                {
                    Incoming.Clear();
                }

                result = Incoming.Select(text => new { update_id = _nextUpdate++, message = new { chat = new { id = 42L }, text } }).ToArray();
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/sendMessage", StringComparison.Ordinal) && Blocked)
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden)
                {
                    Content = new StringContent("""{"ok":false,"description":"Forbidden: bot was blocked by the user"}""", Encoding.UTF8, "application/json"),
                };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/sendMessage", StringComparison.Ordinal))
            {
                Sent.Add(body.GetProperty("text").GetString()!);
                result = new { chat = new { id = body.GetProperty("chat_id").GetInt64() }, text = "" };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new { ok = true, result }), Encoding.UTF8, "application/json"),
            };
        }
    }
}
