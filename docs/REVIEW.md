# Quality review, 2026-12-11

An independent review of `main` at `52e999e` against the standing quality rule in [MISSION.md](MISSION.md): "built in
Germany", meaning reliable, durable and trustworthy. Review only: no code was changed. Every finding below was read in
the code, seen in a test or workflow run, or reproduced against the built assemblies. Line numbers are for `52e999e`.

## Build and test run

| What | Result |
| --- | --- |
| `dotnet build -c Release` (SDK 10.0.116, `TreatWarningsAsErrors`) | **Passed**: 0 warnings, 0 errors. |
| `dotnet test` here (no Docker) | 232 tests: **227 passed, 5 failed**. The 5 failures are the Testcontainers Postgres tests (`FitLedgerOnPostgresTests` x2, `EmailDatesOnPostgresTests` x3). They failed only because this machine has no Docker (`Failed to connect to Docker endpoint`), not because of a code fault. |
| GitHub CI, `52e999e` | **Passed**: 232 of 232 (Catalog 195, Wardrobe 26, Picks 11). The Postgres tests run there. |
| "Read stores" workflow | Last 2 runs succeeded (about 4 minutes each). Run `48782960905` (`bdbac85`) failed. The fix was the absolute output folder (`395639c`). |

I also ran a small throwaway harness, kept outside the repo, against the built `Release` DLLs to confirm five suspected
bugs. The output is quoted where each one is reported (findings 6, 7, 8, 9 and 15).

## Findings

Severity: **blocker** means do not post deals until fixed. **High** breaks a quality rule or data correctness in
normal use. **Medium** is a real defect with a narrower trigger. **Low** is hygiene.

### Rule 3: trustworthy data

**1. No "verified twice" rule exists anywhere. (Blocker)**
- **Where:** `Reporting/DealsReport.cs:121-126` and `:171`, `Persistence/CatalogDbContext.cs:53`.
- **What:** A single reading on the last day becomes `BuyNow`. The harness confirmed that 14 days at 100 followed by one reading at 60 returns `BuyNow`, with the reason "never been this cheap in 15 days". The data model cannot even record a second check: the unique index `(ProductId, VariantKey, ObservedOn)` keeps one row per variant per day, and `PriceWriter` overwrites it (`Collection/PriceWriter.cs:108-124`). A search for "verif" or "twice" finds nothing in the price code.
- **Why it matters:** Rule 3 says no deal is posted unless its price was verified twice. Today, one bad parse or one teaser price goes straight to `DailyPicks` and Telegram.
- **Smallest fix:** Add `SeenCount` and `FirstSeenAt` to `PriceSnapshot`, and increment them when the same price is written again on a later run. In `DealsReport.Assess`, return `StillLearning` (or a new `Unverified` verdict) unless the latest price came from two separate reads at least a few hours apart, or from two independent sources. Add a test for "single reading is never BuyNow".

**2. Price history mixes variants and sources, so "lowest ever" compares unlike things. (High)**
- **Where:** `Reporting/DealsReport.cs:171-177`, and the same logic copied in `Reporting/PriceHistoryService.cs:81-88`.
- **What:** Each day's price is the minimum over *all* variants: every size, every colour, plus the newsletter's `""` variant. If the cheapest size sells out the daily minimum rises. If a cheaper colourway or a newsletter "from" price appears, it looks like a new low. `PickOutcomes` (`PickOutcomes.cs:36-40`) judges "right / wrong" on the same mixed series.
- **Why it matters:** This breaks rule 3 ("the price history behind it is real"). It also skews the 8-of-10 "buy now" metric.
- **Smallest fix:** Assess per `(VariantKey, Currency)`, or at least per colour. A deal row is then one variant's own history. Keep newsletter `""` rows out of a product's per-variant series.

**3. Newsletter prices skip `PriceSanityCheck`. (High)**
- **Where:** `Newsletters/NewsletterImportService.cs:137-211` (write at `:203`).
- **What:** Every other source goes through `PriceSanityCheck`: crawl, extension, watch and Awin via `PriceWriter`, and Wayback and manual imports via `OutsideEvidenceWriter.cs:77`. Sale emails do not. `ExtractionGuard` only checks that the number is printed somewhere in the email. `ARCHITECTURE.md` says "every source is checked before it is saved", and for sale emails that is not true.
- **Smallest fix:** Inject `PriceSanityCheck` into `NewsletterImportService` and call `Reject(...)` before line 199, counting refusals in `ProductsRejected`.

**4. `ExtractionGuard` does not check that a price belongs to its product. (Medium)**
- **Where:** `Newsletters/ExtractionGuard.cs:29-30`.
- **What:** The title must appear somewhere in the email and the price must appear somewhere in the email. Nothing ties them together, so a model that pairs product A's name with product B's price (or with a "was" price) passes.
- **Smallest fix:** Require the price to occur within N characters (say 300) after the title in the squashed text. Add one test with two products whose prices are swapped.

**5. The configured currency is stamped onto Shopify prices, even when the store serves another currency. (High)**
- **Where:** `Collection/ShopifyFeedParser.cs:94` (`Currency: currency`), used by `StoreReader.cs:155` and `ShopifyCollector.cs:24`.
- **What:** `products.json` carries no currency, so the shop's configured currency is used. Shopify Markets prices by visitor country, and the GitHub runner is in the US. `docs/stores-read.md` shows the result for Hilditch & Key:
  - `products.json`: "193.00 GBP".
  - JSON-LD on the very same product page: "193.00 USD".

  One of the two labels is wrong, and the reader calls both "Works".
- **Smallest fix:** When a Shopify product page is read (the reader already does that), compare the JSON-LD `priceCurrency` with the shop's currency. On a mismatch, mark the feed `None: currency mismatch` and refuse to save. In the collector, check one page per run the same way.

**6. `PriceParser` joins separate numbers and misreads dot thousands. (High)**
- **Where:** `Collection/PriceParser.cs:19` (keeps only digits, `.` and `,`) and `:25-42`.
- **What:** Reproduced against the built DLL:

  ```
  Parse("Was $79 Now $59") = 7959      Parse("59 - 99") = 5999      Parse("2 for $30") = 230
  Parse("1.299") = 1.30                Parse("€1.299") = 1.30
  ```

  The text fallbacks feed it: microdata `TextContent` (`JsonLdProductParser.cs:68`), meta tags, and newsletter strings. `PriceSanityCheck` has no upper bound (see finding 11), so 7959 is saved. The next real price then looks like a 99% drop.
- **Smallest fix:** Parse only the *first* number token (`\d[\d.,\s]*\d|\d`, the regex `ExtractionGuard` already has). Treat `d.ddd` with exactly three digits after a single dot as thousands when the currency is EUR or GBP, or return null when it is ambiguous. Add these five cases to `PriceParserTests`, which has only 2 tests today.

**7. JSON-LD offers without their own SKU collapse to the first offer. (Medium)**
- **Where:** `Collection/JsonLdProductParser.cs:189` + `:240` + `:312`.
- **What:** When a `Product` has a `sku` and an `offers` array whose entries have none, every offer gets the product SKU. `DistinctByVariant` then keeps only the first. Reproduced: two offers at 80 and 40 gave "1 offer(s) kept, first price 80.00". The real lowest price and all other sizes are lost silently.
- **Smallest fix:** In `AddOffers`, when more than one offer would share a key, add a suffix (`sku#size` or `sku#index`) instead of dropping them.

**8. The Telegram message claims "in your size" for a price that may not be in their size. (Medium)**
- **Where:** `PickMessage.cs:17` and `DealsReport.cs:171`.
- **What:** The deal price is the cheapest variant of the day, and size is advised per brand (MISSION already notes this). The message still tells the person "Each is in your style, in your size, at a price near its real low."
- **Why it matters:** This is a trust problem in the one place users see.
- **Smallest fix:** Until picks are judged per size, change the line to "in a size we think fits you; check your size's price". Better, use the variant whose `SizeLabel` equals the advised size (the data is already in the snapshots).

**9. Size advice picks the wrong kind of item. (Medium)**
- **Where:** `Wardrobe/Fit/FitAdvisor.cs:65`, `:76-79`, `:113-114`.
- **What:** `ForPersonAsync` passes the product *title* as the category. Reproduced:
  - "The Short Sleeve Newton Sweater Polo" gets the bottoms size "32", because "short" matches.
  - "Bootcut Jeans" gets the shoe size "43", because "boot" matches.
  - "Pantone Tee" gets "32", because "pant" matches.
  - With only a Levi's jeans record, a "Trucker Jacket" gets "32x32 fitted perfectly" at Medium confidence, because the title never equals the record's category and the brand-wide fallback takes any record.

  `PickRule` then sends the pick, because a size was named.
- **Smallest fix:** Match whole words (reuse `StyleQuiz.Words`). Order the checks so that jeans, trousers, chinos and shorts win over "short sleeve". In the brand-wide fallback, only use records whose category kind (top, bottom or shoe) matches the item's kind, otherwise return `Unknown`.

**10. Outside evidence alone can produce `BuyNow`. (Medium)**
- **Where:** `DealsReport.cs:100`.
- **What:** With 0 days of the app's own prices, 3 archived days spread over 21 days are enough for a verdict, marked `LowConfidence`. `PickRule` (`PickRule.cs:48-49`) only subtracts one score point, so it is still told.
- **Why it matters:** Rule 3 says the history must be "real", and archived or hand-typed prices are not the app's own observations.
- **Smallest fix:** `PickRule.Judge` holds back any `LowConfidence` deal until `ownDays >= MinHistoryDays`. The verdict can still show on `/deals`.

**11. `PriceSanityCheck` has no upper bound and no first-day check outside USD. (Medium)**
- **Where:** `Collection/PriceSanityCheck.cs:32-57`.
- **What:** A price far *above* the usual price (finding 6) passes. Category floors only apply when the currency is `FloorCurrency` (USD), so GBP, EUR, AUD and CAD shops have only the `> 0` check on their first day.
- **Smallest fix:** Refuse prices above `usual / MinShareOfUsual`, roughly 6.7x the usual price. Convert floors with a fixed rate table or apply them to every currency in the config.

### Rule 1: tests for every store reader with saved sample pages

**12. No store has a saved sample page. (High)**
- **Where:** `tests/SmartStylist.Modules.Catalog.Tests/Fixtures/`.
- **What:** There are 7 hand-written synthetic pages (`jsonld-product.html`, `shopify-products.json`, `microdata.html`, and so on, 87 to 1,230 bytes) and one hand-written `jcrew-sale.eml`. None is a real page from any of the 15 stores the reader says work: 9 on Shopify and 6 on JSON-LD (A.P.C., Arc'teryx, Barbour, Everlane, GANT Australia, Hilditch & Key, Quince, Red Wing, Reebok, Reigning Champ, SSENSE, Sunspel, Taylor Stitch, Thursday Boots, Vince). `StoreReaderTests` has 3 tests on `shop.example.com`. A store changing its markup would not fail any test. MISSION's own Next up item 1 says this "starts with saved sample pages per working store", so it is known to be undone.
- **Smallest fix:** `read <url>` already saves `read-<host>.html` (`CliCommand.cs:494-499`). Save one product page per working store (and one `products.json?limit=5` per Shopify store) under `Fixtures/stores/<key>.*`. Add one `[Theory]` over the folder asserting title, offer count > 0, price > 0, the expected currency and the variant count. Add a test that fails when a working store in `catalogue.json` has no fixture.

**13. Bot-wall tests test the detector, not the path real requests take. (Medium)**
- **Where:** `Collection/HttpPageFetcher.cs:49-52`, `tests/.../BotWallTests.cs:15`.
- **What:** `BotWallTests` proves `BotWall.Detect(200, ..., "px-captcha")` returns PerimeterX. But `HttpPageFetcher` only calls `BotWall.Detect` for non-2xx responses. A 200 challenge page is returned as HTML and reported "no product data on the page" instead of "Blocked". `BrowserPageFetcher.cs:41` does check 200 pages, so the two fetchers disagree.
- **Smallest fix:** In `HttpPageFetcher.SendAsync`, run `BotWall.Detect` on successful HTML responses too, at least the body-only signs. Add an `HttpPageFetcherTests` case with a 200 PerimeterX body.

**14. Edge cases the tests do not cover. (Low)**

These cases need tests:
- Retry-After given as a past date (see finding 15).
- Shopify page 2 failing (see finding 18).
- A Telegram update whose reply fails (see finding 21).
- Two products whose newsletter prices are swapped (see finding 4).

### Rule 2: health checks

**15. One bad store can abort the whole `read`, and a past `Retry-After` date throws. (High)**
- **Where:** `src/SmartStylist.Worker/CliCommand.cs:305-320`, `Collection/HttpPageFetcher.cs:76` and `:95`.
- **What:** The store loop has no per-store `try/catch`. `StoreReader` only catches fetch exceptions. Any other exception kills the run, no table is written, and the workflow fails without saying which store. One concrete trigger: a 429 whose `Retry-After` is an HTTP date in the past gives a negative `TimeSpan`, and `Task.Delay` throws `ArgumentOutOfRangeException`. That exception is not caught anywhere on this path. The fetcher also uses `DateTimeOffset.UtcNow` instead of the injected `TimeProvider`.
- **Smallest fix:** Wrap `reader.ReadAsync` per store and write a row `Error: <message>` with Best `-`. Clamp the wait to `TimeSpan.Zero` (`wait < TimeSpan.Zero ? TimeSpan.Zero : ...`).

**16. The daily price pipeline has no health check, and `collect` always exits 0. (High)**
- **Where:** `CliCommand.cs:93-110`, `:165`, `.github/workflows/`.
- **What:** The only scheduled cloud job is `read`, which samples one product per store. Price collection is a Hangfire job that runs only where the Worker host runs, and MISSION says Temo's PC is not available. So nothing saves daily prices today, and history, the basis of rule 3, is not growing. When `collect` is run, it returns 0 even if every shop failed, so CI cannot alert on it. A run that read 1 of 300 products is still `Succeeded` (`JsonLdCollector.cs:82-88`, `PriceCollectionService.cs:95-112`).
- **Smallest fix:** Add a scheduled `collect` workflow with the same Postgres pattern (persisted DB, see finding 24). Make `collect` return non-zero when any enabled shop is `Failed`. Record and fail on a sharp drop in `ProductsSeen` against the previous run (for example under 50%).

**17. The read-stores health check only fires on a full break, once. (Medium)**
- **Where:** `.github/workflows/read-stores.yml` (the Python step).
- **What:** It alerts only when Best changes from something to `-`. Three cases go unnoticed:
  - A Shopify store whose feed breaks but whose JSON-LD still works keeps Best = `JsonLd`, so no alert.
  - The broken table is committed, so the next day "before" is already `-` and the break is never reported again.
  - Detail cells hold a product title and price that change often, so the table is committed to `main` almost daily, which is noisy for a "commit straight to main" workflow.
- **Smallest fix:** Compare per method (`Works` to anything else) rather than Best only. Keep the alert failing while a store stays broken, or list "still broken" in the summary. Commit only the Result column, or leave the sample product out of the committed file.

**18. A Shopify error after page 1 loses the shop's whole run. (Medium)**
- **Where:** `Collection/ShopifyCollector.cs:26`.
- **What:** The `catch` only covers page 1. An `HttpRequestException` or timeout on page 3 ends in `PriceCollectionService`'s crash path, which detaches everything (`PriceCollectionService.cs:135-142`), marks the run `Failed` and does not try the next strategy. Pages 1-2 are lost.
- **Smallest fix:** On a later page, stop paging, return what was read and count the failure in `FailedRequests`.

**19. Shops behind an egress always fail on the US runner. (Medium)**
- **Where:** `Collection/EgressRouter.cs:51-54`.
- **What:** Brooks Brothers, Kohl's and Levi's name the `us` egress, which has no proxy configured, so every request throws `EgressNotConfiguredException`. This happens even though the runner already *is* in the US (`docs/stores-read.md` rows for those three).
- **Smallest fix:** When the egress is not configured, go direct. `GeoRedirect` detection already turns a real geo-redirect into `Blocked`. Alternatively, set an env flag in the workflow that ignores egresses.

**20. Failed emails are retried every hour with no limit. (Medium)**
- **Where:** `Newsletters/NewsletterImportService.cs:58`.
- **What:** An email with `Status = Failed` is processed again on every run inside the 14-day lookback window. With the hourly cron that is up to 336 paid model calls for an email that always fails, for example one that hits `max_tokens`.
- **Why it matters:** Rule 4 asks for retries with limits.
- **Smallest fix:** Add `Attempts` to `NewsletterEmail` and skip once it reaches 3.

**21. One failed Telegram reply blocks all picks for everyone, every day. (High)**
- **Where:** `Picks/Telegram/TelegramBot.cs:51`, `:61`, `:65`, `:69`, `Picks/DailyPicks.cs:46`.
- **What:** Inside `SyncLinksAsync`, the reply to `/start` or `/stop` is sent *before* the updates are saved and acknowledged. If that send fails (the user blocked the bot right after `/stop`: Telegram answers 403), the exception leaves the method. The `offset` acknowledgement never happens, so the next run reads the same update and fails again. `DailyPicks.SendAsync` calls `SyncLinksAsync` first, outside any `try`, so no picks go to anyone from then on. A non-JSON error page from Telegram makes `ReadFromJsonAsync` throw `JsonException` (`TelegramBot.cs:93`), which `DailyPicks.cs:77` does not catch either. There are no retries on Telegram calls.
- **Smallest fix:**
  - Save the links and acknowledge the offset first, then send the replies, each in its own `try/catch` that logs.
  - In `DailyPicks.SendAsync`, wrap `SyncLinksAsync` in a `try/catch` that logs and carries on.
  - Treat a `JsonException` like an `InvalidOperationException`.

**22. No guard on Telegram's message length. (Low)**
- **Where:** `PickMessage.cs:11` (`MaxPerMessage = 8`).
- **What:** Each pick adds a title and three reason lines, and nothing keeps the text under Telegram's 4,096-character limit. A long message is rejected. The rejection is caught per person, so that person gets nothing that day and again every day after.
- **Smallest fix:** Build the message pick by pick and stop before 4,000 characters, putting the rest in the "…and N more" line.

### Rule 4: clean code, logging and retries

**23. Plain HTTP has no retry except one retry after a 429. (Low)**
- **Where:** `HttpPageFetcher.cs:68-81`.
- **What:** A timeout, connection reset or 502 on any product page counts as a failure straight away. The limit on the 429 retry is good, but rule 4 asks for retries with limits.
- **Smallest fix:** One retry with a short back-off for `HttpRequestException` without a status, `TaskCanceledException` from a timeout, and 502/504. Never retry a `BlockedByBotWallException`.

**24. The workflow's database starts empty every day. (Medium)**
- **Where:** `read-stores.yml` `services: postgres`.
- **What:** The service container is new each run, so the `read` job's database (platform, watched products, emails) is always empty. A daily price pipeline built the same way would keep no history.
- **Why it matters:** This is a design trap for Next up item 1.
- **Smallest fix:** Before building the pipeline, choose durable storage: a managed Postgres with its URL in an Actions secret, or a `pg_dump` artifact or release asset restored at the start of each run.

**25. Sitemaps can lead to other domains, and robots.txt rules are not read. (High)**
- **Where:** `Collection/SitemapReader.cs:115-123`, `:135`, `:63-68`.
- **What:** Two separate problems:
  - **robots.txt is not respected.** The reader takes only the `Sitemap:` lines from robots.txt. `Disallow` is never read for product pages, `products.json` or sitemaps. MISSION lists "respect robots.txt" as a hard rule.
  - **Sitemaps on other hosts are followed.** The failed read-stores run's log shows the Massimo Dutti reader going to `www.massimodutti.cn/...sitemap-products-md-cn-0.xml.gz`. Product URLs from a foreign-country sitemap would then be priced in the shop's configured currency.
- **Smallest fix:**
  - Parse `User-agent: *` and the app's own `Disallow` rules once per shop and skip disallowed paths. A ~30-line class plus tests is enough.
  - Drop sitemap and product URLs whose host is not the shop's own (`ShopDomains.IsShopPage`).

### Security and configuration

**26. The capture API has no authentication. (Medium now, high once deployed)**
- **Where:** `SmartStylist.Web/Program.cs:56-57`.
- **What:** `POST /api/captures` takes any HTML for any shop and saves it as `PriceSource.Extension` with confidence 1, the same as the app's own crawl. The JSON body forces a CORS preflight, so a hostile web page cannot post. But any process that can reach the port can write fake prices, which become history and deals. `AllowedHosts` is `*`. Today the app listens on localhost, but MISSION plans a public domain.
- **Smallest fix:** Require a shared secret header that the extension stores in `chrome.storage` and the web host reads from user-secrets. Or bind the endpoint to loopback only (`RequireHost("localhost")`).

**27. Product URLs are used as links without a scheme check. (Low)**
- **Where:** `JsonLdProductParser.cs:17-18`, rendered in `Picks.razor` and `Deals.razor`, and sent as a Telegram `<a href>`.
- **What:** The canonical URL from the page is accepted with any scheme. A `javascript:` canonical (from a hostile page or a forged capture, see finding 26) would become a clickable link.
- **Smallest fix:** Accept the canonical only when it is `http` or `https` on the shop's host. Otherwise use the page URL.

**28. Keeping API keys out of the logs depends on one log filter. (Low)**
- **Where:** `AwinFeedImportService.cs:34`, `:66`, `TelegramBot.cs:92`.
- **What:** The Awin key and the Telegram token sit in the URL *path*. They stay out of the logs only because the Worker's `appsettings.json` sets `System.Net.Http.HttpClient` to `Warning`. The Web host's `appsettings.json` has no such filter, so any future call from the web host would log them at Information level.
- **Smallest fix:** Add the same filter to the Web `appsettings.json`, and add a comment next to both filters saying why they exist.

**29. IMAP can fall back to plain text. (Low)**
- **Where:** `Newsletters/ImapMailSource.cs:30`.
- **What:** With `UseSsl = false`, `StartTlsWhenAvailable` allows plain text if the server does not offer STARTTLS, which would send the app password in clear text.
- **Smallest fix:** Use `SecureSocketOptions.StartTls` (required) in the non-SSL case.

**30. Version and housekeeping drift. (Low)**
- **Postgres versions differ:** `docker-compose.yml` runs Postgres 16 and the workflow runs 17. Pick one.
- **Actions on Node 20:** both workflows use `actions/checkout@v4` and `setup-dotnet@v4`, which run on Node 20, and the run log already shows the deprecation warning. Move to v5 and pin by SHA, because the read job has `contents: write`.
- **Run logs pile up:** `RunLogFile` writes one file per run and never deletes old ones.
- **No concurrency guard:** `read-stores.yml` has no `concurrency:` group, so a manual run and the scheduled run can race on the commit.
- **Checked and fine:** the committed `stylist/stylist` database password is local-dev only. Git history holds no real secrets (only `sk-ant-...` placeholders in the README).

## Dead code, duplication and over-engineering

**Delete:**
- **`BrowserJsonLdCollector`** (`Collection/JsonLdCollector.cs:101-120`) and its DI registration (`CatalogModule.cs:86`). No shop uses it (ARCHITECTURE "Known debt"). Keep only the enum value, so old `CollectionRun` rows still read.

**Over-engineered for what it does today:**
- **`EgressRouter`, `GeoRetryEgress` and `EgressNotConfiguredException`** (186 lines). No proxy is configured anywhere, and the runner is already in the US (finding 19). Simplify to "go direct when not configured", or delete until a proxy exists.
- **`PlatformDetector.Detect`** tells apart Magento, WooCommerce, BigCommerce, PrestaShop, Next.js and Nuxt, but the only decision anything makes is "Shopify or not" (`StoreReader.cs:147`). The rest is display text. Keep it if the table is useful, but nothing should grow there.
- **Hand-written DI factories for internal constructors** (`CatalogModule.cs:88-112`, `:141-147`). Five lambdas repeat every dependency by hand and must be kept in step with each constructor. Make the constructors `public` with internal parameter types, or use `ActivatorUtilities.CreateInstance`.
- **`Evidence/ManualPriceImport.cs`** (435 lines, the biggest file in the module) and **`WaybackSeedService`** (296 lines). These are one-off history seeders whose prices count at 0.4 and 0.6 confidence. Once a daily pipeline gives 14 days of the app's own history, plan to retire them, together with the outside-evidence branch of `DealsReport.Assess` (finding 10).

**Duplication:**
- **Daily-minimum and latest-price logic** appears twice: `DealsReport.cs:170-177` and `PriceHistoryService.cs:81-88`. Fixing finding 2 in one place will leave the other wrong.
- **Response-headers-to-dictionary code** appears twice and differs (lower-cased keys or not): `HttpPageFetcher.cs:86-89` and `PlatformDetector.cs:29-31`.
- **Default HTTP headers** (User-Agent, Accept, Accept-Language) are set twice: `CatalogModule.cs:70-72` and `EgressRouter.cs:85-87`.
- **The "detach Products and PriceSnapshots after a failure" loop** appears twice: `PriceCollectionService.cs:135-138` and `NewsletterImportService.cs:213-219`.
- **String shortening** has three versions: `Truncate` in Catalog, `Cut` in `CliCommand.cs:255`, and `Cut` in `DailyPicks.cs:128`, which behave differently (one adds an ellipsis).
- **Money formatting** has three versions: `DealsReport.cs:114`, `PickMessage.cs:37` and `Picks.razor`.
- **`SitemapReader.FirstLine`** is used as a general helper by 8 classes. Move it to `TextExtensions`.
- **The Hangfire setup** is repeated in both `Program.cs` files (already in ARCHITECTURE "Known debt").

**Smaller items:**
- **`StoreReader.ReadPageAsync`'s catch (`:117`)** has no `!cancellationToken.IsCancellationRequested` filter. If the user cancels, the cancellation is turned into an ordinary "request failed" result instead of stopping the run.
- **`AggregateOffer` currency** is not upper-cased (`JsonLdProductParser.cs:227`), while every other offer's currency is.
- **The branch rule conflicts with this request:** MISSION says "commit straight to main (no PRs, no extra branches)". This review is on `review/quality` because you asked for that branch.

## Verdict per rule

| Rule | Verdict | Why |
| --- | --- | --- |
| 1. Tests per store reader with saved sample pages | **Fails** | 0 of 15 working stores have a saved page. The fixtures are synthetic. A store changing its site breaks nothing in CI (finding 12). |
| 2. Health checks and alerts | **Partly** | The daily `read` job fails and GitHub emails when a store goes from working to nothing. But there is no daily price pipeline and so no health check on it, `collect` always exits 0, partial or degraded reads pass, and one bad store or a Telegram update can stop a whole run (findings 15-21). |
| 3. Trustworthy data (verified twice, real history) | **Fails** | No "verified twice" rule at all, and history mixes variants and sources. Newsletter prices skip the sanity check, the parser joins numbers, Shopify currency can be wrong, and outside evidence alone can trigger "buy now" (findings 1-11). |
| 4. Clean code, logging, limited retries | **Partly** | Mostly small and readable, with good structured logging and a bounded 429 retry. But other transient errors get no retry, failed emails retry without limit, there is real duplication, and two over-built parts remain: the egress machinery and the hand-written DI factories (findings 20, 23 and the list above). |

## Top 5 fixes, in order

1. **Gate deals on "verified twice" and per-variant history** (findings 1, 2, 10). Add `SeenCount`, assess per `(VariantKey, Currency)`, and hold back `LowConfidence` picks. Nothing should reach Telegram or the channel before this.
2. **Make prices correct before they are saved** (findings 3, 5, 6, 7, 11). Fix the price parser to read only the first number and handle dot thousands. Run the sanity check on newsletter prices and give it an upper bound. Refuse a Shopify feed whose page currency differs from the shop's.
3. **Save real sample pages per working store and test them** (finding 12). 15 fixtures, one `[Theory]`, and a test that fails when a working store has no fixture.
4. **Build the daily pipeline with durable storage and real health signals** (findings 16, 24, 15, 13, 19). Scheduled `collect` with a persisted database, non-zero exit on failed shops, per-store `try/catch` in `read`, bot walls detected on 200 pages, and direct requests when no egress is configured.
5. **Remove the poison-message and unlimited-retry loops** (findings 21, 20). Acknowledge Telegram updates before replying, guard `SyncLinksAsync`, and cap newsletter attempts at 3.

## What is genuinely solid

- **Build hygiene:** `TreatWarningsAsErrors`, central package management with transitive pinning, and Newtonsoft pinned past its known vulnerability. The build is clean and CI runs all 232 tests green, Postgres tests included.
- **The model is never trusted with money:** `ExtractionGuard` keeps a price only if it is printed in the email, rejects invented names, and parses prices in code. The structured-output schema keeps the model to fixed fields.
- **An honest bot-wall stance:** walls are named by vendor (`BotWall`), never solved or evaded, and the browser keeps its real fingerprint. The read table says plainly which stores block and why.
- **One `PriceWriter`** serves crawl, extension, watch and Awin, with the sanity check (except for emails), matching by id or URL, and batched saves. A unique index per variant and day stops duplicate rows.
- **Clear module boundaries:** Catalog and Wardrobe are independent and Picks sits on top. Each module has its own schema, and migrations are per module.
- **Testable time and HTTP:** `TimeProvider` is used throughout, and a fake web (`TestHost`) drives `StoreReader`, `HttpPageFetcher` and the collectors in tests.
- **Configuration is checked at start:** `QualityCatalogue.Problems` refuses duplicate keys, two shops on one host and brands with no price route. Secrets live in user-secrets or environment variables, and none are in git history.
- **The deal rule is simple and explains itself:** no percentage thresholds, every verdict carries a readable reason, and `PickOutcomes` measures the 8-of-10 goal from later prices without asking anyone. Once it works per variant and checks twice (fix 1), it is a good core.
- **`StyleQuiz`** is pure, small and well tested (10 tests).
- **The daily read workflow** is a good start on rule 2: it runs, publishes its table, writes a step summary and fails loudly when a working store stops working.
