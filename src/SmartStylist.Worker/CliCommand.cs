using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Catalog;
using SmartStylist.Modules.Catalog.Affiliates;
using SmartStylist.Modules.Catalog.Collection;
using SmartStylist.Modules.Catalog.Domain;
using SmartStylist.Modules.Catalog.Evidence;
using SmartStylist.Modules.Catalog.Newsletters;
using SmartStylist.Modules.Catalog.Persistence;
using SmartStylist.Modules.Catalog.Reporting;
using SmartStylist.Modules.Catalog.Tips;
using SmartStylist.Modules.Picks;
using SmartStylist.Modules.Picks.Persistence;
using SmartStylist.Modules.Picks.Telegram;
using SmartStylist.Modules.Wardrobe.Persistence;
using SmartStylist.Modules.Wardrobe.Style;

namespace SmartStylist.Worker;

internal sealed record CliCommand(string Name, IReadOnlyList<string> ShopKeys, int? Limit, bool UseBrowser, string? Folder,
    string? Date = null, string? Size = null, bool SaveSamples = false)
{
    private static readonly string[] Commands =
        ["collect", "report", "migrate", "install-browser", "read", "newsletters", "awin", "awin-feeds", "wayback", "import-prices", "watch", "catalogue", "picks", "tips"];

    public static CliCommand? Parse(string[] args)
    {
        if (args.Length == 0 || !Commands.Contains(args[0], StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var shops = new List<string>();
        int? limit = null;
        var useBrowser = false;
        string? folder = null;
        string? date = null;
        string? size = null;
        var saveSamples = false;
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] is "--limit" && i + 1 < args.Length)
            {
                limit = int.Parse(args[++i], CultureInfo.InvariantCulture);
            }
            else if (args[i] is "--date" && i + 1 < args.Length)
            {
                date = args[++i];
            }
            else if (args[i] is "--size" && i + 1 < args.Length)
            {
                size = args[++i];
            }
            else if (args[i] is "--folder" && i + 1 < args.Length)
            {
                folder = args[++i];
            }
            else if (args[i] is "--browser")
            {
                useBrowser = true;
            }
            else if (args[i] is "--samples")
            {
                saveSamples = true;
            }
            else if (!args[i].StartsWith('-'))
            {
                shops.Add(args[i]);
            }
        }

        return new CliCommand(args[0].ToLowerInvariant(), shops, limit, useBrowser, folder, date, size, saveSamples);
    }

    public async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        if (Name == "install-browser")
        {
            // Downloads the Chromium build that matches the Microsoft.Playwright package. No PowerShell needed.
            return Microsoft.Playwright.Program.Main(["install", "chromium"]);
        }

        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var runLog = provider.GetRequiredService<RunLogFile>();

        if (Name == "read" && ShopKeys.Count > 0 && ShopKeys[0].StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return await ReadPageAsync(provider.GetRequiredService<StoreReader>(), cancellationToken);
        }

        if (Name is "migrate" or "collect" or "newsletters" or "awin" or "read" or "wayback" or "import-prices" or "watch" or "catalogue" or "picks" or "tips")
        {
            await provider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync(cancellationToken);
            await provider.GetRequiredService<WardrobeDbContext>().Database.MigrateAsync(cancellationToken);
            await provider.GetRequiredService<PicksDbContext>().Database.MigrateAsync(cancellationToken);
            await provider.GetRequiredService<ShopCatalogSync>().SyncAsync(cancellationToken);
        }

        var failed = false;
        if (Name == "collect")
        {
            failed = await CollectAsync(services, provider, runLog, cancellationToken);
        }

        if (Name == "newsletters")
        {
            await ImportNewslettersAsync(provider, runLog, cancellationToken);
        }

        if (Name == "read")
        {
            await ReadStoresAsync(provider, runLog, cancellationToken);
        }

        if (Name == "wayback")
        {
            await WaybackAsync(provider.GetRequiredService<WaybackSeedService>(), runLog, cancellationToken);
        }

        if (Name == "import-prices")
        {
            await ImportPricesAsync(provider.GetRequiredService<ManualPriceImport>(), runLog, cancellationToken);
        }

        if (Name == "watch")
        {
            await WatchAsync(provider.GetRequiredService<BrowserWatchService>(), runLog, cancellationToken);
        }

        if (Name == "catalogue")
        {
            var text = new StringWriter();
            ReportPrinter.Print(await provider.GetRequiredService<CatalogueReport>().BuildAsync(cancellationToken), text);
            Console.Write(text);
            runLog.WriteLine($"Catalogue:{Environment.NewLine}{text}");
        }

        if (Name == "picks")
        {
            await PicksAsync(provider, runLog, cancellationToken);
        }

        if (Name == "tips")
        {
            failed = await TipsAsync(provider, runLog, cancellationToken);
        }

        if (Name is "awin" or "awin-feeds")
        {
            await AwinAsync(provider.GetRequiredService<AwinFeedImportService>(), runLog, cancellationToken);
        }

        if (Name is "collect" or "report")
        {
            var report = await provider.GetRequiredService<DataQualityReport>().BuildAsync(cancellationToken);
            var text = new StringWriter();
            ReportPrinter.Print(report, text);
            Console.Write(text);
            runLog.WriteLine($"Report:{Environment.NewLine}{text}");
        }

        Console.WriteLine($"Run log: {runLog.FilePath}");
        return failed ? 1 : 0;
    }

    /// <summary>A run in which a store read under half the products of its last good run counts as a failure.</summary>
    private const double MinShareOfLastRun = 0.5;

    /// <summary>Stores collected at the same time. Each store keeps its own pause between requests.</summary>
    private const int StoresAtOnce = 4;

    /// <summary>
    /// Collects each enabled store (or the ones named) in its own scope, so one store's failure never stops the
    /// others. Stores run side by side (one at a time per store, so each keeps its own pace), except Shopify stores and
    /// browser stores: Shopify rate-limits a machine across all its stores, and there is one browser, so each of those
    /// groups runs one store after another. Run one by one, the stores took longer than the 90-minute job limit.
    /// Returns true when any store failed or read far fewer products than last time, so the exit code is 1.
    /// </summary>
    private async Task<bool> CollectAsync(IServiceProvider services, IServiceProvider provider, RunLogFile runLog, CancellationToken cancellationToken)
    {
        var db = provider.GetRequiredService<CatalogDbContext>();
        var shops = await db.Shops.AsNoTracking()
            .Where(s => ShopKeys.Count > 0 ? ShopKeys.Contains(s.Key) : s.Enabled && !s.Dropped)
            .OrderBy(s => s.Key)
            .Select(s => new { s.Key, Strategy = s.ConfiguredStrategy == CollectorStrategy.Auto ? s.DetectedStrategy : s.ConfiguredStrategy })
            .ToListAsync(cancellationToken);
        var lanes = shops
            .GroupBy(s => s.Strategy switch
            {
                CollectorStrategy.SitemapJsonLd or CollectorStrategy.UniqloApi => s.Key,     // own host, own pace
                CollectorStrategy.BrowserJsonLd => "browser",
                _ => "shopify",                                                               // Shopify, or tried first
            })
            .Select(g => g.Select(s => s.Key).ToList())
            .OrderByDescending(lane => lane.Count)
            .ToList();
        var unknown = ShopKeys.Except(shops.Select(s => s.Key)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException($"Unknown shop(s): {string.Join(", ", unknown)}. Check Catalog:Shops in catalogue.json.");
        }

        var problems = new System.Collections.Concurrent.ConcurrentBag<string>();
        await Parallel.ForEachAsync(lanes, new ParallelOptions { MaxDegreeOfParallelism = StoresAtOnce, CancellationToken = cancellationToken },
            async (lane, laneCancellation) =>
            {
                foreach (var key in lane)
                {
                    if (await CollectShopAsync(services, key, runLog, laneCancellation) is { } problem)
                    {
                        problems.Add(problem);
                    }
                }
            });

        foreach (var problem in problems.Order())
        {
            Console.WriteLine($"PROBLEM {problem}");
            runLog.WriteLine($"PROBLEM {problem}");
        }

        return problems.Count > 0;
    }

    /// <summary>Collects one store in a fresh scope (a small, isolated DbContext). Returns its problem, or null.</summary>
    private async Task<string?> CollectShopAsync(IServiceProvider services, string key, RunLogFile runLog, CancellationToken cancellationToken)
    {
        await using var shopScope = services.CreateAsyncScope();
        var shopDb = shopScope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var lastGood = await shopDb.CollectionRuns.AsNoTracking()
            .Where(r => r.Shop.Key == key && r.Status == RunStatus.Succeeded)
            .OrderByDescending(r => r.StartedAt).Select(r => (int?)r.ProductsSeen).FirstOrDefaultAsync(cancellationToken);
        var run = await shopScope.ServiceProvider.GetRequiredService<PriceCollectionService>().CollectAsync(key, Limit, cancellationToken);
        var line = $"{key,-16} {run.Status,-10} {run.Strategy?.ToString() ?? "-",-14} {run.ProductsSeen,5} products {run.SnapshotsWritten,6} prices";
        Console.WriteLine(line);
        runLog.WriteLine(line);

        if (run.Status != RunStatus.Succeeded)
        {
            return $"{key}: failed ({run.Error?.Split(" | ")[0]})";
        }

        if (run.PagesFailed > run.ProductsSeen)
        {
            return $"{key}: {run.PagesFailed} pages failed, only {run.ProductsSeen} products read";
        }

        return lastGood is > 0 && run.ProductsSeen < lastGood * MinShareOfLastRun
            ? $"{key}: read {run.ProductsSeen} products, last good run {lastGood}"
            : null;
    }

    /// <summary>picks [person] | picks send | picks link &lt;person&gt; | picks outcomes. A person is a profile id or name.</summary>
    private async Task PicksAsync(IServiceProvider provider, RunLogFile runLog, CancellationToken cancellationToken)
    {
        void Say(string line)
        {
            Console.WriteLine(line);
            runLog.WriteLine(line);
        }

        var action = ShopKeys.FirstOrDefault()?.ToLowerInvariant();
        var everyone = await provider.GetRequiredService<StyleProfiles>().ListAsync(cancellationToken);
        var named = action is "link" or "send" or "outcomes" ? ShopKeys.Skip(1).FirstOrDefault() : ShopKeys.FirstOrDefault();
        var people = named is null
            ? everyone
            : everyone.Where(p => p.Id.ToString(CultureInfo.InvariantCulture) == named || p.Name.Equals(named, StringComparison.OrdinalIgnoreCase)).ToList();
        if (people.Count == 0)
        {
            Say(named is null ? "No style profiles yet: take the quiz on /style first." : $"No profile called {named}. Profiles: {string.Join(", ", everyone.Select(p => $"{p.Id} {p.Name}"))}");
            return;
        }

        try
        {
            if (action == "send")
            {
                var sent = await provider.GetRequiredService<DailyPicks>().SendAsync(cancellationToken);
                if (sent.Count == 0)
                {
                    Say("Nobody has linked Telegram yet: run `picks link <person>` and open the link.");
                }

                foreach (var result in sent)
                {
                    Say($"{result.Person,-16} {result.Told,3} new picks sent, {result.AlreadyTold,3} told before{(result.Error is null ? "" : $"  ERROR {result.Error}")}");
                }

                return;
            }

            if (action == "link")
            {
                var bot = provider.GetRequiredService<TelegramBot>();
                if (bot.IsConfigured)
                {
                    await bot.SyncLinksAsync(cancellationToken);
                }

                foreach (var person in people)
                {
                    var link = await bot.LinkAsync(person.Id, cancellationToken);
                    Say($"{person.Name,-16} {link ?? "set Picks:Telegram:BotName first (see README)"}");
                }

                return;
            }
        }
        catch (InvalidOperationException ex)
        {
            Say(ex.Message);
            return;
        }

        if (action == "outcomes")
        {
            var outcomes = provider.GetRequiredService<PickOutcomes>();
            foreach (var person in people)
            {
                Say($"{person.Name,-16} {(await outcomes.SummarizeAsync(person.Id, cancellationToken)).Describe()}");
            }

            return;
        }

        var picks = provider.GetRequiredService<DailyPicks>();
        foreach (var person in people)
        {
            var judged = await picks.PreviewAsync(person.Id, cancellationToken);
            Say($"{person.Name}: {judged.Count(p => p.Judgement.Tell)} picks to tell, {judged.Count(p => !p.Judgement.Tell)} held back (fresh deals on catalogue brands: {judged.Count})");
            foreach (var pick in judged)
            {
                var d = pick.Deal;
                Say($"  {(pick.Judgement.Tell ? "TELL" : "hold"),-4} {pick.Judgement.Score,2}/10 {d.Price,8:0.00} {d.Currency} {pick.Brand,-14} {d.Title.Ellipsis(50),-50} " +
                    (pick.Judgement.Tell ? $"size {pick.Size.Size}" : pick.Judgement.HeldBack));
            }
        }
    }

    private async Task ImportNewslettersAsync(IServiceProvider provider, RunLogFile runLog, CancellationToken cancellationToken)
    {
        IMailSource source = Folder is null
            ? new ImapMailSource(provider.GetRequiredService<IOptions<NewsletterOptions>>().Value.Imap)
            : new EmlFolderMailSource(Folder);
        NewsletterImportResult result;
        try
        {
            result = await provider.GetRequiredService<NewsletterImportService>().ImportAsync(source, cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidOperationException or DirectoryNotFoundException)
        {
            // Setup problems (no mailbox access, wrong folder path): one clear line instead of a stack trace.
            Console.WriteLine(ex.Message);
            runLog.WriteLine(ex.Message);
            return;
        }


        foreach (var email in result.Processed)
        {
            var subject = email.Subject.Length > 50 ? email.Subject[..50] + "…" : email.Subject;
            var line = $"{email.Shop?.Key ?? email.From,-24} {email.Status,-14} {email.PricesWritten,4} prices {email.ProductsRejected,3} rejected  {subject}" +
                (email.Error is null ? "" : $"{Environment.NewLine}{"",24} {email.Error}");
            Console.WriteLine(line);
            runLog.WriteLine(line);
        }

        Console.WriteLine($"{result.Processed.Count} emails read, {result.AlreadyRead} skipped as already read.");
    }

    /// <summary>
    /// Checks how each store can be read (Shopify products.json, Product data on a page, sale emails) and writes the
    /// table to stores-read.md (or --folder) for docs/STORES.md. No shop keys = every shop that is not dropped.
    /// </summary>
    private async Task ReadStoresAsync(IServiceProvider provider, RunLogFile runLog, CancellationToken cancellationToken)
    {
        var db = provider.GetRequiredService<CatalogDbContext>();
        var reader = provider.GetRequiredService<StoreReader>();
        var shops = await db.Shops.Where(s => (ShopKeys.Count == 0 && !s.Dropped) || ShopKeys.Contains(s.Key))
            .OrderBy(s => s.Key).ToListAsync(cancellationToken);
        var readings = new List<(string Currency, StoreReading Reading)>();
        var rows = new List<string>
        {
            UseBrowser ? "Product pages opened in Chrome." : "Plain HTTP.",
            "",
            "| Store | Platform | Shopify .json | Page JSON-LD | Sale emails | Best |",
            "| --- | --- | --- | --- | --- | --- |",
        };
        foreach (var shop in shops)
        {
            StoreReading reading;
            try
            {
                reading = await reader.ReadAsync(shop, UseBrowser, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One store failing in an unexpected way is that store's row, never the end of the run.
                var error = new MethodCheck(ReadMethod.ShopifyJson, MethodResult.None, $"error: {ex.Message.Split('\n')[0]}");
                reading = new StoreReading(shop.Key, shop.Name, "-",
                    [error, error with { Method = ReadMethod.JsonLd }, error with { Method = ReadMethod.Email }]);
            }

            readings.Add((shop.Currency, reading));
            var line = $"{shop.Key,-16} {reading.Platform,-24} best: {reading.Best?.Method.ToString() ?? "nothing yet"}";
            Console.WriteLine(line);
            runLog.WriteLine(line);
            foreach (var check in reading.Checks)
            {
                var detail = $"{"",18}{check.Method,-12} {check.Result,-9} {check.Detail}";
                Console.WriteLine(detail);
                runLog.WriteLine(detail);
            }

            // A working method shows only "Works": the sample product changes daily and would make a commit every day.
            string Cell(ReadMethod method) => reading.Check(method) switch
            {
                { Result: MethodResult.Works } => "Works",
                var c => $"{c.Result}: {c.Detail.Replace("|", "/")}",
            };
            rows.Add($"| {shop.Name} | {reading.Platform} | {Cell(ReadMethod.ShopifyJson)} | {Cell(ReadMethod.JsonLd)} | {Cell(ReadMethod.Email)} | {reading.Best?.Method.ToString() ?? "-"} |");
        }

        if (SaveSamples)
        {
            await StoreSamples.SaveAsync(Path.GetFullPath(Folder ?? "."), readings, cancellationToken);
        }

        var file = Path.GetFullPath(Path.Combine(Folder ?? ".", "stores-read.md"));
        await File.WriteAllLinesAsync(file, rows, cancellationToken);
        Console.WriteLine($"Table saved to {file}: paste it into docs/STORES.md.");
    }

    /// <summary>
    /// Seeds price history from archive.org copies. Arguments are "core" (the long-running products in
    /// Catalog:CoreProducts), shop keys (their products with under two weeks of prices) or product page addresses.
    /// With no arguments the core products go first, then every shop. --limit caps the shop products (default 20);
    /// 12 copies are read per product.
    /// </summary>
    private async Task WaybackAsync(WaybackSeedService wayback, RunLogFile runLog, CancellationToken cancellationToken)
    {
        const int copies = 12;
        var urls = ShopKeys.Where(k => k.StartsWith("http", StringComparison.OrdinalIgnoreCase)).ToList();
        var core = ShopKeys.Count == 0 || ShopKeys.Contains("core", StringComparer.OrdinalIgnoreCase);
        var shops = ShopKeys.Except(urls).Where(k => !string.Equals(k, "core", StringComparison.OrdinalIgnoreCase)).ToList();
        var results = new List<WaybackSeedResult>();
        if (core)
        {
            results.Add(await wayback.SeedCoreAsync(copies, cancellationToken));
        }

        foreach (var url in urls)
        {
            results.Add(await wayback.SeedUrlAsync(new Uri(url), null, copies, cancellationToken));
        }

        if (shops.Count > 0 || ShopKeys.Count == 0)
        {
            results.Add(await wayback.SeedShopsAsync(shops, Limit ?? 20, copies, cancellationToken));
        }

        foreach (var note in results.SelectMany(r => r.Notes))
        {
            Console.WriteLine(note);
            runLog.WriteLine(note);
        }

        var summary = $"Wayback: {results.Sum(r => r.Products)} products, {results.Sum(r => r.PagesRead)} archived pages read, " +
                      $"{results.Sum(r => r.PagesWithPrice)} with a price, {results.Sum(r => r.PricesAdded)} prices added as outside evidence.";
        Console.WriteLine(summary);
        runLog.WriteLine(summary);
    }

    /// <summary>
    /// Imports dated prices written down elsewhere: a CSV, or the Wardrobe doc's Recommended and Near-misses tables
    /// pasted into a .md file as they are. --date gives the day for rows without one.
    /// </summary>
    private async Task ImportPricesAsync(ManualPriceImport import, RunLogFile runLog, CancellationToken cancellationToken)
    {
        if (ShopKeys.Count == 0 || !File.Exists(ShopKeys[0]))
        {
            Console.WriteLine("Usage: import-prices <file.csv|file.md> [--date 2026-11-20]");
            Console.WriteLine("  Columns by name: date, price (\"~~$98~~ $54\" also gives the was price), url or a link in any cell,");
            Console.WriteLine("  and optional title/item, shop, currency, was/list_price, size, colour. Saved as ManualHistory (least certain).");
            return;
        }

        DateOnly? defaultDate = null;
        if (Date is not null)
        {
            if (!DateOnly.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                Console.WriteLine($"--date '{Date}' not understood: use 2026-11-20.");
                return;
            }

            defaultDate = parsed;
        }

        using var reader = File.OpenText(ShopKeys[0]);
        ManualImportResult result;
        try
        {
            result = await import.ImportAsync(reader, cancellationToken, defaultDate);
        }
        catch (FormatException ex)
        {
            Console.WriteLine(ex.Message);
            return;
        }

        foreach (var line in result.Skipped)
        {
            Console.WriteLine($"skipped {line}");
            runLog.WriteLine($"skipped {line}");
        }

        var summary = $"{result.Rows} rows read, {result.PricesAdded} prices added as outside evidence, {result.Skipped.Count} skipped.";
        Console.WriteLine(summary);
        runLog.WriteLine(summary);
    }

    /// <summary>
    /// The real-Chrome watch for shops that only load in a browser (BrowserWatch in Catalog:Shops):
    /// watch add &lt;url&gt; [--size M] | watch remove &lt;url&gt; | watch list | watch run.
    /// </summary>
    private async Task WatchAsync(BrowserWatchService watch, RunLogFile runLog, CancellationToken cancellationToken)
    {
        var action = ShopKeys.FirstOrDefault()?.ToLowerInvariant();
        var url = ShopKeys.Skip(1).FirstOrDefault() is { } raw && Uri.TryCreate(raw, UriKind.Absolute, out var parsed) ? parsed : null;
        switch (action)
        {
            case "add" when url is not null:
                Console.WriteLine(await watch.AddAsync(url, Size, cancellationToken));
                break;
            case "remove" when url is not null:
                Console.WriteLine(await watch.RemoveAsync(url, cancellationToken) ? $"No longer watching {url}." : $"{url} was not watched.");
                break;
            case "list":
                foreach (var w in await watch.ListAsync(cancellationToken))
                {
                    Console.WriteLine($"{w.Shop.Key,-14} {w.Size ?? "-",-6} {w.LastCheckedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "never",-16} {w.Url}" +
                                      (w.LastError is null ? "" : $"  ({w.LastError})"));
                }

                break;
            case "run":
                var visits = await watch.RunAsync(cancellationToken);
                foreach (var visit in visits)
                {
                    var line = $"{visit.Shop,-14} {visit.Outcome}  {visit.Url}";
                    Console.WriteLine(line);
                    runLog.WriteLine(line);
                }

                Console.WriteLine(visits.Count == 0 ? "Nothing due: every watched page was visited recently." : $"{visits.Count} pages visited.");
                break;
            default:
                Console.WriteLine("Usage: watch add <url> [--size M] | watch remove <url> | watch list | watch run");
                break;
        }
    }

    /// <summary>
    /// Reads r/frugalmalefashion and checks each lead on the shop. Off (exit 0) without an approved Reddit app; a
    /// configured run that cannot read Reddit returns true, so the workflow fails and GitHub emails Temo.
    /// </summary>
    private static async Task<bool> TipsAsync(IServiceProvider provider, RunLogFile runLog, CancellationToken cancellationToken)
    {
        void Say(string line)
        {
            Console.WriteLine(line);
            runLog.WriteLine(line);
        }

        if (!provider.GetRequiredService<IOptions<TipOptions>>().Value.Configured)
        {
            Say("Tips off: set Tips:ClientId and Tips:ClientSecret of an approved Reddit app (see docs/TIPS.md).");
            return false;
        }

        try
        {
            var run = await provider.GetRequiredService<TipCheckService>().RunAsync(cancellationToken);
            Say($"Tips: {run.PostsRead} posts read, {run.Leads.Count} about catalogue brands, {run.Leads.Count(l => l.Read)} product pages read at the shop.");
            foreach (var lead in run.Leads)
            {
                Say($"  {lead.PostId,-8} {lead.Brand,-18} {lead.Outcome}");
            }

            if (run.PostsRead == 0)
            {
                Say("PROBLEM: Reddit gave no posts: the listing format or access may have changed.");
                return true;
            }

            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or FormatException
                                   && !cancellationToken.IsCancellationRequested)
        {
            Say($"PROBLEM: Reddit could not be read: {ex.Message.FirstLine()}");
            return true;
        }
    }

    private async Task AwinAsync(AwinFeedImportService awin, RunLogFile runLog, CancellationToken cancellationToken)
    {
        try
        {
            if (Name == "awin-feeds")
            {
                // What Awin offers: joined programmes are imported by "awin" when Awin:FeedIds is empty.
                foreach (var feed in (await awin.ListFeedsAsync(cancellationToken)).OrderByDescending(f => f.Joined).ThenBy(f => f.AdvertiserName))
                {
                    Console.WriteLine($"{(feed.Joined ? "joined" : "-"),-7} feed {feed.FeedId,-7} advertiser {feed.AdvertiserId,-7} {feed.Products,7} products  {feed.Region,-3} {feed.AdvertiserName} · {feed.FeedName}");
                }

                return;
            }

            foreach (var result in await awin.ImportAsync(cancellationToken))
            {
                var line = $"{result.ShopKey ?? "-",-16} feed {result.Feed.FeedId,-7} {result.Products,6} products {result.Prices,7} prices  {result.Feed.AdvertiserName}" +
                    (result.Error is null ? "" : $"  error: {result.Error}");
                Console.WriteLine(line);
                runLog.WriteLine(line);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException)
        {
            // No API key, or Awin refused it: one clear line instead of a stack trace.
            Console.WriteLine(ex.Message);
            runLog.WriteLine(ex.Message);
        }
    }

    // read <product url> [--browser] [--folder <dir>]: what the parser reads from one page; saves the HTML for tuning
    // (to the folder when given, named after the host and the page, for saving real pages as test fixtures).
    private async Task<int> ReadPageAsync(StoreReader reader, CancellationToken cancellationToken)
    {
        var url = new Uri(ShopKeys[0]);
        var result = await reader.ReadPageAsync(url, UseBrowser, "USD", cancellationToken);

        if (result.Html is not null)
        {
            var name = Folder is null ? $"read-{url.Host}" : $"{url.Host.Replace("www.", "")}-{Path.GetFileNameWithoutExtension(url.AbsolutePath.TrimEnd('/'))}{System.Text.RegularExpressions.Regex.Replace(url.Query, "[^A-Za-z0-9]+", "-").TrimEnd('-')}";
            var file = Path.GetFullPath(Path.Combine(Folder ?? ".", $"{name}.html"));
            await File.WriteAllTextAsync(file, result.Html, cancellationToken);
            Console.WriteLine($"Saved the page to {file}");
        }

        if (result.Product is not { } product || result.Error is not null)
        {
            Console.WriteLine($"No price found: {result.Error}");
            return 1;
        }

        Console.WriteLine($"{product.Title} | brand: {product.Brand ?? "-"} | id: {product.ExternalId}");
        foreach (var offer in product.Offers.Take(20))
        {
            Console.WriteLine($"  {offer.SizeLabel ?? "(no size)",-14} {offer.Price,9:0.00} {offer.Currency}" +
                $"{(offer.ListPrice is { } was ? $"  was {was:0.00}" : "")}  in stock: {offer.InStock?.ToString() ?? "?"}");
        }

        return 0;
    }
}
