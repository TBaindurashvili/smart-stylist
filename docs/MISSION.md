# Mission

**An AI stylist that dresses people well for little money, with no time spent shopping.**

It learns a person's style, plans their wardrobe and buys only what is worth it: high-quality
items at a price that is really low. Then it gets them delivered to Georgia without the forwarder
hassle. Over time the user "is what the app wears": they look good, spend less and spend no time
choosing.

A user says after a month: *"I stopped buying things I don't wear, I saved money, and I didn't
spend time shopping."*

## Who it is for

- **Any shopper in Georgia** (men's and women's), then Armenia, then the region (Azerbaijan,
  Kazakhstan, Uzbekistan, Kyrgyzstan, Moldova; Russian reaches most of it). Not Russia or Belarus
  (sanctions). A new country must be configuration (currency, customs rule, forwarders), not code.
- It is a **product**, not a personal tool. Temo is the first user; the first outside user
  comes **within 3 months (by end of February 2027)**.

## What it must do

Temo's priority answers (Nov 25) were close together: all of these matter. Landed cost scored
lowest (4), "is this sale real" next (5), and the rest equal (6).

1. **Know the person's style.** Style quizzes that detect what they want and can steer to a new
   style at any time. Sizes per brand (a fit ledger) so the size is right first time.
1. **Plan the wardrobe.** What's missing, what to skip, what goes with what.
2. **Buy smart.** Is the sale real, buy now or wait, always with a reason. No fixed % thresholds:
   a deal is a price near the item's realistic low.
3. **Quality first.** Cover every source of high-quality clothing, because different users have
   different styles; never push low-quality items just because they are cheap.
4. **Notify intelligently.** It speaks up on its own when it finds something really worth it for
   *this* person (quality, fit, style, price). No fixed number of alerts and no simple threshold.
   Channels: daily email, Telegram, the website and phone push.
6. **Real cost to Georgia.** Price + shipping + forwarder + VAT/fees, in GEL.
7. **Forwarders in one place.** Declare and track parcels across forwarders from the app instead
   of logging in to each forwarder's site. Forwarders are partners, not competitors.

Success after 3 months: **"I stopped buying things I don't wear"** and **"I saved money"**.
"Buy now" must be right **8 times out of 10**.

## How we build

- **Quality over speed.** Temo has under 3 hours a week, so every change must be worth keeping.
- Keep the codebase small and clean: refactor and delete regularly, prefer simple designs, test
  what matters, and follow good development practice (CI, reviews of our own work, clear docs).
- Parse data carefully and in detail. A wrong price is worse than no price.
- **Built like German engineering: reliable, durable, trustworthy** (Temo, 2026-12-11). Every change keeps these:
  - Tests for every store reader with saved sample pages per store, so a store changing its site fails a test
    instead of silently returning nothing.
  - Health checks: each daily run reports which stores failed and alerts Temo when a store breaks.
  - Trustworthy data: no deal is posted unless its price was verified twice and the price history behind it is real.
  - Clean code: small, readable parts, logging, retries with limits, nothing clever.
- Work is committed straight to `main`, with no pull requests (Temo, 2026-12-25); tests pass before each commit and
  Temo pulls `main` to test. The workflow, rules and definition of done are in [CLAUDE.md](../CLAUDE.md) and
  [specs/README.md](specs/README.md).
- Hard rules: never solve CAPTCHAs, never log in to shops on a user's behalf without them doing
  it themselves, never automate checkout, respect robots.txt and terms, rate-limit per site, never
  recommend splitting shipments to avoid customs, keep secrets in user-secrets.

## Roadmap

Product shape: the morning stylist routine Temo already uses, made repeatable for other people.
One shared pool of deal sources (feeds, a shared brand inbox, page data, the extension) and a
personal filter on top (style, sizes, "buy now or wait"). Coverage grows through **affiliate
feeds**: be on every feed that exists. Networks accept sites with an audience, so the public
deals channel is the engine for both users and feeds.

Each stage has Temo's own steps (outside the code) and a check that says the stage is done.

**Stage 1 - Foundation (December 2026)**
- Temo: open a public Telegram deals channel (the domain waits until everything else works); create the shared
  app Gmail and subscribe it to every catalogue shop's newsletter; apply to the networks the
  research names, in its order.
- Code: shared inbox import; networks research; post real deals to the channel.
- Check: channel posts at least 3 real deals a week; shared inbox brings sale prices daily;
  applications sent to every network on the list.

**Stage 2 - Friends (January 2027)**
- Temo: pick 2-3 friends whose style the catalogue covers; each fills in the style quiz.
- Code: smart pick score and daily picks on Telegram (both done Nov 25; Temo creates the bot).
- Check: each friend gets picks for 2+ weeks; "buy now" right 8 of 10 times (track every
  call and its outcome).

**Stage 3 - First outside users (February 2027)**
- Temo: reapply to networks that declined, with channel and user numbers.
- Code: sign-up and own profile without Temo's help.
- Check: at least one person Temo did not set up uses it weekly; a second network accepted.

**Stage 4 - Real cost and forwarders (spring 2027)**
- Landed cost in GEL on every pick, then forwarder declarations and tracking. Then Armenia.

**Direction check.** A weekly review (scheduled, Sunday) reads this file, the commits and the
data, and writes one entry to [REVIEWS.md](REVIEWS.md): stage progress against its check,
the signals below, and one sentence on whether we are still heading towards the mission. Signals:
- Coverage: catalogue brands with a working price source; feeds/networks accepted.
- Value: picks sent, "buy now" hit rate, money saved, items bought and worn.
- Reach: channel followers, active users outside Temo.
- Health: codebase size trend, CI green, Temo's hours that week.

## Next up

**Feature freeze since 2026-12-16** (Temo: the app works but feels fragile). Nothing below starts until these are
done, in order, each approved by Temo:

0. **Discovery and audit.** Market research, product (vision, core journey, backlog), UX research, design system in
   [discovery/](discovery/README.md); then the [app audit](specs/001-app-audit/spec.md) is finished on top of it and
   becomes the rebuild specs. The items below wait and will be re-ordered by the backlog.

Each item is one worker thread. When one is done, tick it, add what was learned, and keep this
list at 3-5 items. Plan set by Temo on 2026-12-11: affiliate networks are not accepting the
applications, so the app must read product data itself. Do these in order.

1. **Daily pipeline.** Save prices to the database every day for a price history, decide with
   simple rules when a price is a real low, and use a small model only to write the post text.
   It runs on GitHub Actions (Temo's PC is not available). Starts with saved sample pages per
   working store as tests, and the "verified twice" rule before anything counts as a deal.
2. **Telegram bot and channel**, once there are deals to post.
3. **Domain and site, last**, once the rest runs properly. Temo already owns temodev.org; buy
   nothing before then.

Later: shared brand inbox (one app Gmail subscribed to every catalogue shop), first outside user
(sign-up, own profile, own picks), Sovrn price comparison once there is an API key, picks judged
per size, close the catalogue's gaps, landed cost per forwarder (a first GEL estimate is done), forwarder declarations and tracking,
phone app, Armenia.

## Done

- **My style page polished** (2026-12-13, third page of the one-page-at-a-time polish; stories agreed with Temo first).
  Pictures first: liked outfits, loved brands as product photos, colours; empty parts hidden behind one "Add" line
  instead of "Not set"; the long avoided-words list gone. Each part has "Change", which opens only that quiz step and
  saves back to the board, so nobody redoes six steps to fix one thing. One person at a time with the "For" switch.
  Streamed with loading and didn't-load states; axe clean, 44 px targets, phone in two columns. Learned: brand photos
  ignored the person's sex (a women's Everlane tee on a man's board, in the quiz too); now filtered by who they shop for.

- **Deals page polished** (2026-12-13, second page of the one-page-at-a-time polish, run as a scrum team: need and
  stories agreed with Temo first, [doc](https://claude.ai/artifact/5MjCLU8pSKiEzxcNWAfmyC)). Status figures and long
  explanations gone; four plain tabs; glance cards with pictures first; a person sees only what their style allows; a
  visitor gets an All / Women / Men switch; loading, didn't load, nothing yet and list states; buttons 44 px; axe clean.
  A failed profile read no longer crashes a page (person picker). Learned: Barbour's product codes say the sex (L/M),
  and items with no word for it (socks, caps, many A.P.C. pieces) rightly show in both.

- **Today page polished** (2026-12-13, Temo's ask: one page at a time, each finished and approved before the next).
  Purpose, user task and done criteria are in [DESIGN.md](DESIGN.md) (Screens, Today). Now server-rendered and
  streamed (first bytes in ~5 ms, full page ~0.25 s locally) with five states: loading, didn't load (retry, never a
  crash page; the app's error page is now plain words too), welcome, nothing today, picks. Welcome has an editorial
  photo block; picks show the strongest six (two per brand at most) with "Show all"; with no verdict yet, Today shows
  real items the shops marked down, tagged "Still learning" and filtered to the person's style, instead of an empty
  block. Copy rewritten for a first visit. Fixed on the way: cards called the shop's crossed-out price "usually"
  (now "marked down from"), "(W)"/"(M)" and Mary Jane items reached the other sex's picks, "Teens" items showed as
  adult, "in your size One size", a broken picture showed its alt text, "View at shop" was a 16 px target, the person
  picker needed a live connection. axe (WCAG AA) clean on phone and desktop. Learned: Uniqlo, Arc'teryx and Red Wing
  products have no picture URL in the database, so their cards show the brand initial (a store-reader fix); Deals is
  next once Temo approves Today. Second pass the same day after Temo's feedback ("texts and numbers no one will read"):
  status figures, step list, method explanations and the held-back list removed from Today; short "glance" cards;
  one line per block; footer cut to two lines.

- **Pages that explain themselves, picture quiz, stylist layer** (2026-12-13, Temo's ask). Every page says what it is,
  what the app is doing (status panel: shops, items, prices read today, days of history, when verdicts can come) and
  what to do next. "Style quiz" is in the menu: outfit photos one at a time, brands as product photos, colours.
  New **My wardrobe** page: what you own per slot, a plan toward a working wardrobe ("First a navy coat… then a pair of
  boots"), and picks that would overfill a slot are held back. Every pick says why in one line (price, size, what it
  goes with, gap it fills). Georgia price with forwarder shipping, fees and 18% VAT over 300 GEL (rates of 11 Dec in
  `Picks:Georgia`). "Love it" / "Not for me" taps on deals nudge brands and hide items. Not built: "this brand drops in
  January" advice (needs a year of prices; pages say so), and quiz option C (photos of your own clothes), later.

- **Reddit deal tips** (2026-12-13, Temo's ask). `tips` CLI and a step in Collect prices: new r/frugalmalefashion posts
  that name a catalogue brand are leads. A linked product page on that brand's shop is read on the shop, and from then
  on it is crawled like any known product, so it becomes a deal only through the twice-read and history rules. Nothing
  from a post (price, code, link, text) is stored. See [TIPS.md](TIPS.md). Learned: Reddit closed RSS on 2026-11-13,
  blocks requests without OAuth, needs every new app approved (register before 2027-01-12), and closes its public API in
  March 2027. Commercial use needs Reddit's written approval, so the paid app needs a deal with Reddit or must drop
  this source at launch. It stays off until Temo has an approved app.

- **Today page for a first visit** (2026-12-12). A visitor with no style profile used to get a blank, forever
  "Loading…" home page. Now `/` has three states (`DailyPicks.TodayAsync`, a test for each): a welcome with one
  "Take the style quiz" button and today's best deals; for a person with no picks, a plain line saying so and the best
  deals; otherwise the picks as before. Best deals = "buy now" read twice, judged on our own history (no outside
  evidence), quality brands only. Cards now show "save $X" against the usual price. Learned: the price database has
  only two days of history (Dec 11-12), so no real "buy now" exists yet and the best-deals block honestly says "No deal
  passed our checks today" until about two weeks of daily prices build up.

- **Redesign** (2026-12-12). [UX-REVIEW.md](UX-REVIEW.md) listed what was confusing, ugly or slow; Temo picked the calm
  stylist look with a price bar and chart, written down in [DESIGN.md](DESIGN.md). Built: a Today home (`/`) with the day's
  picks as picture cards, Deals as cards with verdict tabs, an item page with the price bar and a 90-day chart, admin
  pages moved under `/admin`, Telegram as a greeting plus one photo per pick with a "View at shop" button, and an
  extension popup that leads with the verdict. Learned: a deal's price is the cheapest size of the day, so the pick now
  says when that is not the person's size; most quiz and form pages only got the new look, not a rethink. Temo may
  still rebase the look on a ready-made template.

- **Store reader** (2026-12-11). `Collection/StoreReader` + the `read` CLI (replaces `detect` and `probe`): for each
  store it tries Shopify `products.json`, then the Product data on a product page (plain HTTP, or Chrome with
  `--browser`), and counts what its sale emails gave; it names a bot wall when it meets one. Results per store in
  [STORES.md](STORES.md). Learned: 6 more catalogue stores are Shopify (Todd Snyder, Everlane, Hilditch & Key,
  Sunspel, GANT Australia, A.P.C.), now switched on, so 11 stores have a full feed; 27 rely on sale emails only and
  10 have nothing yet (mostly women's: Theory, Vince, Madewell, Aritzia, Sezane, & Other Stories, Quince). Page
  JSON-LD for the untried stores needs Temo's `read` run: the cloud cannot reach shop sites.

- **Networks research** (2026-11-25). [NETWORKS.md](NETWORKS.md): every fashion affiliate network and aggregator,
  what a small Georgian publisher needs, how it pays, its feed or API, which catalogue brands it carries, an apply
  order and a tracker with reapply dates. Order: finish Awin and CJ; apply now to FlexOffers, Sovrn Commerce and
  Admitad; Rakuten and Partnerize once wearworth.app is live; impact.com, AvantLink and Skimlinks with numbers in Feb.
  Learned: Payoneer is the one payout route that works everywhere (PayPal in Georgia may be send-only); Rakuten's
  brands are moving onto impact.com over 2026-27, so one later impact acceptance covers both; Sovrn's price
  comparison API (180M products) can price items without a programme; Awin alone reaches ~13 catalogue brands;
  about 17 brands are still unmapped and are best checked from inside a network's advertiser directory.

- **Smart pick and notification** (2026-11-25). New Picks module (schema `picks`) on top of Catalog and Wardrobe.
  A fresh deal on a quality-catalogue brand is told to a person only when price ("buy now"), style
  (`StyleQuiz.Match` finds something of theirs, nothing excludes it) and size (ledger or usual size) all say yes; a
  0-10 score (price 4, style 3, size 3) only orders. No pick, no message; an item is sent again only if cheaper.
  Telegram: one bot, a per-person `t.me/<bot>?start=<code>` link, `/stop` to leave; daily at 06:30 UTC once
  `Picks:Telegram:BotToken` is set. `/picks` page and `picks` CLI (`link`, `send`, `outcomes`). Every pick sent is
  kept and checked 30 days later: right if no lower price was seen, so the 8-of-10 check needs nobody to report back.
  Learned: a deal row is the cheapest variant of the day, so a "buy now" may not be in their size (size is judged per
  brand, not per variant: a later fix); products still have no kind-of-item field, so the usual-size fallback reads
  the title; "still learning" items (under 14 days of history) are never sent, so picks start slowly on new sources.

- **Style profile and quiz** (2026-11-25). `/style`: one profile per person (Temo, then friends; men's, women's or
  both), a five-step quiz (love / skip catalogue brands, style words read from them, want / never kinds of item and
  free no-go words, usual sizes) and a live list of catalogue brands that fit the person. `StyleQuiz.Match` scores a
  brand or item for a person; the next item builds on it. The fit ledger is now per person and falls back to the
  quiz's usual size. Learned: the catalogue's style words are uneven ("classic" is on 17 of 41 brands, 14 words on
  one brand), so loving brands says more than picking words; products have no kind-of-item field yet, so matching an
  item uses its title words. No sign-in yet: the person is picked on each page (`?person=ID`); sign-up is the "First outside user" item.
  Old fit records moved to a profile called "Me".

- **Quality catalogue** (2026-11-25). `catalogue.json` in the Catalog module: 41 brands (36 for women, 37 for men) with
  categories, style words and why each is quality, and 51 shops (brand stores and retailers). Each brand shows its best
  working price source (1 feed, 2 page data, 3 sale emails, 4 extension) and what was priced in 30 days: `catalogue`
  CLI and `/catalogue`. Learned: Temo's Gmail already gets ~35 quality shops' newsletters, so sale emails are today's
  main source (29 brands); only Uniqlo has a daily feed, J.Crew and lululemon the Chrome watch, and about 9 brands (mostly
  women's) have nothing yet. Awin applications sit on brands because they are country stores (Lacoste UK/FR/DE); two
  shops on one site are refused because the extension could not tell them apart. Blocked shops now say who blocks them
  (`BlockedBy`); Under Armour stays dropped; Dressup.ge stays for the extension. Taylor Stitch and Reigning Champ were
  missing from the extension; a test now checks every shop is covered.

- **Codebase health pass** (2026-11-25). Architecture note in [ARCHITECTURE.md](ARCHITECTURE.md). Learned: the
  code had little dead code but one big copy: the product + price save was written three times, and Awin prices
  skipped the sanity check. Now one `PriceWriter` serves crawl, extension, browser watch and Awin. Blocked shops
  stay in config (they still match emails, feeds and the extension); the quality catalogue will curate them.
