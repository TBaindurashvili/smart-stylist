# 001: App audit and rebuild direction

Status: Findings approved (Temo, 2026-12-16). The rebuild direction is finished after Discovery is approved.
Audited: 2026-12-16, `main` at 16897ad · Comes from: Temo, 2026-12-16: "the app works but feels fragile and low quality"

## Summary for Temo

The app is not badly written. It is fragile because it **has no home**: nothing runs all the time, the database is a
file passed between GitHub Actions runs, the website only exists when someone starts it on a PC, and most of the ways
prices get in never run on their own. On top of that it grew fast (62 commits straight to `main` in December, no
review), so it now carries many half-used features, and the parts a person sees were polished one page at a time
without a shared design system.

The five biggest causes, in order:

1. **No always-on runtime.** Scheduled work runs on GitHub Actions cron, which starts hours late or skips runs. Collect
   prices is meant to run twice a day; it ran **once a day** on Dec 13, 14 and 15. The Hangfire scheduler in the Worker
   is built but never runs anywhere, because no machine runs the Worker.
2. **The database is a 2 MB file in a GitHub release**, downloaded, restored, changed and uploaded again by every run,
   with `--clobber` and no older copies. One bad run can wipe the price history, which is the product's whole value.
3. **Only 1 of 7 ways a price gets in runs automatically.** The daily crawl works (16 of 50 shops). Sale emails,
   Awin feeds, the Chrome watch, the extension, Wayback and Reddit tips all need Temo's PC, a key, or a programme
   acceptance; `docs/stores-read.md` shows no sale email read for any shop in 60 days.
4. **Item data is guessed.** There is no field for kind of item, sex or picture for some stores: they are guessed from
   title words (`AdultClothing`, title matching in `StyleQuiz.Match`), which is why women's items and candles reached
   men's picks before. Picks judge size per brand, not per variant.
5. **Too much code for what is used**, and pages built before a design system existed. Catalog alone is 8,300 lines in
   78 files; the CLI is one 670-line file; the quiz page is 617 lines.

## How this was checked

Read the code, docs and workflow files on `main`; GitHub Actions run history for Collect prices, Read stores and CI;
the `price-db` release; `docs/stores-read.md` (latest daily read); `docs/RELEASE-CHECK.md` (Dec 13); line counts per
module. Not done here: running the web app and measuring it page by page (that is the UX research step in Discovery),
and asking real users.

## Findings

Severity: **4** loses or corrupts data or blocks release, **3** makes the app unreliable, **2** makes it slow or hard
to change, **1** cosmetic.

### A. Getting prices (scraping and sources)

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| A1 | 16 of 50 catalogue shops can be read; 24 are blocked by bot walls (Akamai, Cloudflare, DataDome, Kasada, PerimeterX). Women's coverage is thinnest. | `docs/stores-read.md` | 3 |
| A2 | Shopify rate-limits the runner (HTTP 429): Read stores failed on Dec 13 because of it. Shared GitHub runner IPs make this worse over time. | Run 2026-12-13T19:18, commit 4011fb5 | 3 |
| A3 | Sale emails, the source that covered 29 brands in November, have not run in 60 days: they need IMAP and an Anthropic key on a machine that is on. | `docs/stores-read.md` "NotTried" for every shop | 3 |
| A4 | Seven ways in (crawl, Chrome watch, extension, Awin, emails, Wayback, manual CSV) plus Reddit tips and an egress proxy, each with its own code, config and docs; only the crawl runs on schedule. | ARCHITECTURE.md price pipeline table; collect-prices.yml runs only `tips` (off) and `collect` | 2 |
| A5 | Good: every reader has a saved real page as a fixture test, prices are sanity-checked, robots.txt is obeyed, blocked shops are named and left alone. | `tests/.../Fixtures/stores`, `PriceSanityCheck`, `RobotsRules`, `BotWall` | keep |

### B. Running on a schedule

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| B1 | GitHub cron is best-effort. A workaround fires every 2 hours and a script decides if a run is "due"; still one collect a day instead of two. | collect-prices.yml, `.github/scripts/due.sh`; runs Dec 13-15 | 3 |
| B2 | Two schedulers for the same work: Hangfire recurring jobs in the Worker (collect, watch, emails, Awin, picks) and Actions workflows. Only Actions actually runs. | `RecurringJobsSetup.cs`, workflows | 2 |
| B3 | "Verified twice" depends on two reads; with one run a day it falls back to "seen the day before", so a deal takes 2 days to confirm and a missed run delays everything. | `DealsReport` `SeenCount`, MISSION.md quality rule | 3 |
| B4 | Daily picks on Telegram are scheduled in Hangfire only, so they would never be sent today even with a bot token. | `RecurringJobsSetup.cs` `DailyPicksJob` | 3 |

### C. Data and storage

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| C1 | The only copy of the price history is `catalog.dump` in the `price-db` release, overwritten on every run. No backups, no restore test. A failed restore with an existing release stops the run (good), but a run that saves a damaged database replaces the good one. | collect-prices.yml "Save the price database" | 4 |
| C2 | Products have no kind-of-item, sex or audience fields; they are guessed from titles and URLs every time a page or pick is built. | `AdultClothing`, `StyleQuiz.Match` on title words, RELEASE-CHECK "Item gender is guessed" | 3 |
| C3 | Uniqlo, Arc'teryx and Red Wing products have no picture URL, so cards show a letter. | today-polish notes, MISSION.md | 2 |
| C4 | Only ~5 days of the app's own history exist; "buy now" needs 14, so no real deal is possible before about Dec 26 if runs keep going. | RELEASE-CHECK, Actions history | 3 |
| C5 | Most database tests run on in-memory SQLite; only 2 test files use real Postgres. SQLite already hid a real UTC bug once. | `tests/*` (5 SQLite files vs 2 Testcontainers files) | 2 |

### D. Speed

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| D1 | Deals, Today, Item and Picks rebuild the deals report by loading every product with 90 days of snapshots into memory and judging each variant in C#. It is cached, but the first load after a restart takes ~8 s, and the cost grows with every day of prices (40,000+ prices a run). | `DealsReport.BuildAsync`, today-polish notes | 2 |
| D2 | Verdicts are computed at read time instead of once after each collect, so every host repeats the work and the website's speed depends on the size of the history. | same | 2 |
| D3 | Streamed pages stay on "Loading..." when JavaScript is off; the quiz needs a live server connection. | today-polish notes, `Quiz.razor` InteractiveServer | 1 |

### E. Code structure

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| E1 | ~14,000 lines of app code (without migrations), 8,300 of them in Catalog; Collection alone is 3,800. Much of it serves sources that do not run (A4). | line counts per folder | 2 |
| E2 | Large files that do many things: `CliCommand.cs` 670 lines (every CLI verb), `Quiz.razor` 617, `ManualPriceImport.cs` 435, `JsonLdProductParser.cs` 432. | `wc -l` | 2 |
| E3 | Hangfire setup is copied in both hosts; some services use `internal` constructors registered by hand. | ARCHITECTURE.md "Known debt" | 1 |
| E4 | No tests for web pages, the CLI or the Actions scripts; the collect, deals, picks path is not tested end to end on Postgres. | RELEASE-CHECK "Gaps in test coverage" | 3 |
| E5 | Docs drift: README (403 lines) still says Hangfire runs one daily job per shop for 15 shops; MISSION.md (233 lines) is half a "Done" log. | README, MISSION.md | 1 |
| E6 | Good: modules with one schema each and one-way dependencies; one `PriceWriter` for all live sources; pure verdict logic with tests (435 test cases, CI green). | ARCHITECTURE.md, CI | keep |

### F. Product and experience

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| F1 | The website is not hosted anywhere; it runs only when started on a PC with a restored database. A user cannot open it. | README, no deploy workflow | 4 |
| F2 | No sign-in: anyone with the address can open Admin and change every profile. | RELEASE-CHECK blocker 3 | 4 |
| F3 | Pages were polished one at a time on a template (Atelier Kō) translated by hand into `app.css`, before a design system or UX research existed; there is no shared component set, so quality differs page to page. | DESIGN.md, UX-REVIEW.md | 2 |
| F4 | The core journey is not defined: the app has Today, Deals, Item, Style, Quiz, Wardrobe, Fit, Catalogue, Admin and shop pages, but no agreed "one thing a user does every day". | page list in `Components/Pages` | 3 |

### G. How it was built

| # | Finding | Evidence | Sev |
| --- | --- | --- | --- |
| G1 | 62 commits straight to `main` since Dec 1 (20+ on Dec 13 alone), each by the same session that wrote it, with no review. | `git log` | 3 |
| G2 | Work started from short chat prompts; acceptance criteria existed only for the page polish series. | memory of the threads, MISSION.md | 2 |

## Rebuild goals (acceptance criteria for "not fragile")

These are the measurable targets every rebuild spec must move toward. They describe what, not how; the how is chosen
in each plan after Discovery.

### S1. Prices are collected on time, every time

As Temo, I want the collection to run when it should without me watching, so that history builds every day.

- **Given** a normal week, **when** it ends, **then** every enabled store was read at least twice a day on at least 13
  of 14 runs, and each miss alerted Temo the same day.
- **Given** a store returns nothing or is blocked, **when** the run ends, **then** the run report names it and the
  other stores still finish.

### S2. Price history can't be lost

- **Given** any run, **when** it fails halfway or writes bad data, **then** the history from before the run is still
  there and can be restored in under 15 minutes with written steps.
- **Given** the backups, **when** a restore is tested monthly, **then** it succeeds (checked by a scheduled job).

### S3. Item facts are stored, not guessed

- **Given** a product saved from any source, **when** it is stored, **then** it has kind of item, audience
  (women / men / unisex / kids) and a picture, or it is marked "incomplete" and never shown to users.

### S4. Pages are fast

- **Given** a year of prices, **when** a user opens Today or Deals, **then** the page is complete in under 1 second on
  a phone (verdicts are ready before the user asks).

### S5. A user can use it without Temo's PC

- **Given** a friend with a link, **when** they open it, **then** they can sign in, take the quiz and see their own
  picks; nobody can see or change another person's data.

### S6. Less code, one way per job

- **Given** the rebuild is done, **when** the code is counted, **then** app code is smaller than today's ~14,000
  lines, every source that runs has a test and a schedule, and every source that does not run is deleted.

### S7. Every change is reviewed

- **Given** any change, **when** it reaches `main`, **then** it came through a pull request with a spec, a fresh
  review and Temo's merge (this workflow).

## Rebuild direction (draft, to confirm after Discovery)

Order is by risk to data first, then trust, then looks. Discovery (market, product, UX, design system) decides which
features survive and what the core journey is, so phases 3-4 will change.

1. **Give it a home.** One small always-on host (a cheap VPS or a managed container service) running the Worker and
   Web with a managed Postgres that has daily backups. One scheduler. Actions keeps CI only. This alone fixes B1-B4,
   C1 and F1.
2. **Make the data pipeline boring.** Collect twice a day, then compute verdicts once and store them; store item
   facts (kind, audience, picture) at write time; Postgres tests for the pipeline end to end. Fixes C2, C3, D1, D2, E4.
3. **Cut to the core journey.** Delete or park sources and pages that do not serve the journey Discovery picks
   (candidates: Wayback, manual CSV, Chrome watch, egress proxy, Reddit tips, Awin until accepted, Catalogue and shop
   admin pages). Split the CLI. Fixes A4, E1, E2, E5, F4.
4. **Rebuild the screens on the new design system**, with sign-in. Fixes F2, F3, D3.

## Out of scope

Building anything. This spec only describes what is wrong and what "fixed" means.

## Questions for Temo (all answered)

1. ~~Are you willing to pay for an always-on host and a managed database (roughly $5-25 a month)?~~ **Answered
   2026-12-16: yes.** The architect brings Temo the exact option and price; Temo signs up and pays.
2. ~~First audience?~~ **Decided 2026-12-16:** Temo plus a few friends by end of February. Personal picks come
   before any public Telegram channel, so quality is proven on real users first.
3. ~~Sale emails back?~~ **Decided 2026-12-16:** yes, 16 of 50 shops is too thin. The server reads one shared app
   Gmail. Temo creates it and subscribes it to the newsletters (exact steps given when the server is ready); until
   then the rebuild builds on shop pages.
