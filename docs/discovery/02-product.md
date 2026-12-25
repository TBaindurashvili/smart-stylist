# Product

Status: Approved (Temo merged, 2026-12-23; channel choice still open) · Builds on: [01-market.md](01-market.md) (approved 2026-12-23) and the
[app audit](../specs/001-app-audit/spec.md) (findings approved 2026-12-16) · Written: 2026-12-23 · Agent: product-owner

References like **[M3]** point to the numbered sources in 01-market.md. **A1**, **C2**, **S5** and so on are findings and
goals in the app audit. "Guess" marks a judgement that has no source.

## Summary for Temo

1. **Vision.** Wearworth tells you, in the morning, the one thing worth buying today: something your wardrobe is
   missing, in your size, at a price that is really low, with the cost at your door in GEL. Most days it says nothing.
2. **The core journey** is the morning routine you ran for seven weeks, made to work for a friend: quiz once, then a
   short email only when a real pick exists, a pick page that shows why, then "bought it" and "wore it". Today's app
   has most of the pieces, but a friend can't use it: there is no hosted site, no sign-in, and picks only go out on
   Telegram from a scheduler that never runs.
3. **Channel: parked** (Temo, 2026-12-25: "lets make it work what we have now then worry about notification"). No
   notification work until the rest works; the Telegram bot stays as it is. The recommendation was **email for personal picks, the website as home**, and no Telegram
   channel. Only 7% of Georgian internet users use Telegram [M25], and Facebook or Instagram bots can't send a daily
   pick for free (rule below). A public Facebook and Instagram page can come later, at the "public" stage.
4. **Backlog for the next 3 months**: 11 items. The first five specs: give the app a home with backups, store item
   facts and verdicts once per run, cut unused sources and pages, sign-in for friends, and (parked) the daily pick email.
5. **Open:** whether the new 3 GEL per kg clothing fee applies to personal parcels over 300 GEL is still unconfirmed
   [M10]. A forwarder has to be asked before the GEL price can be called exact (backlog item 11).

## Vision

**You buy less, wear everything you buy, and pay less for it, without spending your evenings on sale emails.**

A Georgian who buys quality Western clothes today reads newsletters, checks sales by hand, guesses sizes, works out
customs in their head and juggles forwarders [M7][M9][M28]. Wearworth takes over the first, hardest half of that: it
knows the person's style, sizes and what their wardrobe is missing, watches the shops every day, and speaks up only
when an item is really near its low for that person, with a plain reason and the full price to their door in GEL. The
person still decides and buys on the shop's own site. Over months, the proof is in their own numbers: GEL saved and
items worn, not items bought.

Later, the second half (parcels, declarations and delivery across several forwarders) joins the same app, because no
app covers more than one forwarder today [M42] and the single-forwarder apps are poorly rated [M40][M41].

## Positioning

For **a Georgian who buys quality Western brands from abroad a few times a season** and is tired of guessing whether a
sale is real, which size to order and what it will cost at home, **Wearworth is a personal shopping stylist** that
tells you when something you need, in your size, is really at its low, and what it costs at your door in GEL.
**Unlike** wardrobe apps (Indyx, Whering, Cladwell), it knows prices; **unlike** deal apps (Lyst, Honey, Google
price tracking), it knows your style and size and judges the price from its own history instead of the shop's "was"
label; **unlike** forwarders, it helps before you buy [M21][M22][M31][M37][M38][M39][comparison table in 01].

What we do not compete on: virtual try-on and avatars (Alta needs big money for it [M15]), chat as the main screen
(Daydream [M13]), and coupons (Honey's trust collapse [M37]).

## The core user journey

One journey, the one that must be excellent. It is Temo's morning stylist routine, which he used daily from 3 October
to 23 November 2026 [M28], made repeatable for a friend.

Status today: **exists** (works and can be kept), **weak** (exists but is fragile or wrong in ways that matter),
**missing**.

| # | Step | Channel | Today | Evidence |
| --- | --- | --- | --- | --- |
| 1 | Temo sends a friend a link; the site opens on their phone | Web | **Missing**: the site runs only on a PC | Audit F1 |
| 2 | The friend signs in with their email and sees only their own data | Web | **Missing**: no sign-in, anyone can open Admin | Audit F2, S5 |
| 3 | Style quiz in about 5 minutes: who they shop for, loved brands as photos, outfits, colours, usual sizes | Web | **Exists**, weak: one 617-line page that needs a live server connection | Audit E2, D3 |
| 4 | Say what the wardrobe needs: pick the few slots to fill (a navy coat, boots), not log every item owned | Web | **Weak**: My wardrobe page exists; adding is slow and the gap list is not the centre | 01 Reddit lesson [M23], Cladwell gap list [M31] |
| 5 | The app reads the shops twice a day and keeps its own price history | Server | **Weak**: 16 of 50 shops, once a day, history in one overwritten file | Audit A1, B1, C1 |
| 6 | When price (really low, read twice), style, size and a gap all say yes, the friend gets **one short email** that morning; no pick, no email | Email | **Weak**: the pick rule exists; it only sends on Telegram, from a scheduler that never runs | Audit B4; channel below |
| 7 | The pick page: photo, one-line why, price chart against its own history, their size in stock, cost at the door in GEL, "Buy at the shop" | Web | **Exists**, weak: size judged per brand, not per size in stock; GEL estimate misses the new fee | Audit finding 4, C2; [M10] |
| 8 | They buy on the shop's site themselves (the app never checks out) | Shop | Outside the app by rule | CLAUDE.md hard rules |
| 9 | Tap "Bought it" or "Not for me"; after it arrives, "Fits / too big / too small"; a month later, "Worn 3+ times?" | Email + web | **Weak**: "Love it / Not for me" and the fit ledger exist; "Bought" and "Worn" are missing | 01 Success table |
| 10 | Once a month: "You saved X GEL on N items; buy-now was right 8 of 10" | Email | **Missing** (the 30-day outcome check exists inside the app) | 01 Success table, MISSION.md |

Steps 6 to 10 repeat. The moment of value is step 7: a pick the friend trusts enough to buy. The product works when
friends keep coming back to step 9, week after week (01 Success: weekly use, 4 weeks in a row).

### Channel: parked

**Parked by Temo on 2026-12-25**: make what exists work first, decide notifications later. Nothing is built
or removed for notifications until then, and the Telegram bot stays as it is. The recommendation below waits for
that decision.

**Recommend: email for personal picks, the website as the home, no Telegram channel for Georgia.**

- **Telegram reaches few Georgians.** 7% of internet users use it, against 88% on Facebook (Caucasus Barometer 2024)
  [M25][M11]. A public Telegram deals channel, as MISSION.md Stage 1 plans, would talk to a small group.
- **Facebook Messenger and Instagram bots can't send daily picks for free.** Meta's policy gives a business 24 hours
  after the user's last message to reply; outside that window only narrow "message tags" (not promotional) or paid
  sponsored messages are allowed (Meta, "Messenger Platform and IG Messaging API Policy Overview", read 2026-12-23,
  https://developers.facebook.com/docs/messenger-platform/policy/policy-overview). A pick is promotional, so a pick
  sent on a morning when the friend hasn't written to the bot would break the rule or cost money.
- **Email works for everyone** and is already a MISSION.md channel ("daily email"). It fits a message that comes only
  when worth it, and its links open the pick page. Guess: friends in their 30s read email on their phones daily; ask
  them in week one.
- **The public presence comes later, on Facebook and Instagram**, at the "public" stage, posting the best verified
  deals and guides to grow an audience (DataReportal: Facebook ad reach 3.05 million, Instagram 1.85 million in
  Georgia [M24]). That audience is also what affiliate networks want before they accept us (01 Willingness to pay).
- **The Telegram bot that exists today** would be deleted once email works (CLAUDE.md: no turned-off features). If
  Armenia or the region later needs Telegram, it comes back with its own spec. Guess: Telegram is bigger there; 01
  did not check.

If Temo prefers to keep Telegram for the friends phase (it is already built), backlog item 5 shrinks to "send the
existing Telegram picks from the new scheduler", and email comes before outside users.

## What we stop doing

Everything below is in today's app. "Delete" means removed in the cut item (backlog 6); a deleted thing comes back only
with its own spec.

| Feature | Serves the journey? | Decision | Reason |
| --- | --- | --- | --- |
| Daily crawl (Shopify, JSON-LD, Uniqlo API) | Step 5 | **Keep** | The one source that runs on its own, with fixture tests (A5) |
| Sale emails | Step 5 | **Change**: one shared app Gmail read by the server | Decided 2026-12-16; covered 29 brands in November but has not run in 60 days (A3) |
| Extension ("save from browser") | Partly: the "should I buy this?" moment (Phia [M36]) | **Keep, don't extend** | It runs whenever someone uses it; not needed for friends; revisit at "public" |
| Chrome watch (J.Crew, lululemon) | No: needs Temo's PC | **Delete** | Never runs on schedule (A4) |
| Egress proxy | No | **Delete** | No proxy exists; blocked shops stay blocked even from US runners |
| Wayback and manual CSV price import | No: verdicts must rest on the app's own history | **Delete** | CLAUDE.md: "the history behind it is the app's own" |
| Reddit tips | No | **Delete** | Off; Reddit needs an approved app and written consent for commercial use, and closes its API in March 2027 |
| Awin feed import | Not yet | **Delete** | Untested on real Awin; no programme with a feed has accepted us. Re-add with a spec when one does |
| Hangfire jobs and the CLI verbs for deleted sources | No | **Delete** | Two schedulers for one job (B2); one scheduler stays on the new host |
| Telegram bot and pick message | Step 6 only if Temo keeps Telegram | **Keep as is** (channel parked) | See channel |
| Today page | Steps 6-7 | **Change**: becomes the home that shows today's picks or "nothing worth it today" | Already the closest page to the journey |
| Deals page | Partly | **Change**: becomes "Watching", the person's own items and why each is "wait" | Every markdown is not a deal (Lyst [M39]) |
| Item page | Step 7 | **Keep, improve** | Price chart and GEL exist; add size in stock and the fee |
| Quiz + My style board | Step 3 | **Change**: one flow, split into small parts | Audit E2, D3 |
| My wardrobe | Step 4 | **Change**: gap slots first, owned items optional | Reddit: logging everything is why wardrobe apps die [M23] |
| Fit page | Step 9 | **Change**: folded into the pick's "Fits?" tap and the profile | One fewer page to keep |
| Catalogue and shop pages, Admin | Not for friends | **Keep, Temo-only** behind sign-in | Needed to run the shop list |
| Price history and drops API | No caller except the extension | **Keep the one the extension uses**, delete the rest | Smaller code (S6) |
| Landing site and guides (separate repo) | Not in the app | **Keep** as is | Costs nothing; useful at "public" |

## Backlog

Prioritised. Effort is a Guess for agent-built work that Temo reviews: **S** = one pull request, **M** = 2-4,
**L** = 5 or more. At under 3 hours a week Temo can review about two small pull requests a week (Guess), so the
next 3 months carry roughly items 1-11. Confidence says how sure we are the item moves its metric.

| # | Item | Why (finding) | Value to the user | Effort | Confidence | Metric |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | **A home with backups**: one always-on host for Worker and Web, managed Postgres with daily backups and a tested restore, one scheduler; Actions keeps CI | Audit F1, C1, B1, B2, B4; goals S1, S2 | The app is there when a friend opens it; history can't be lost | L | High | 13 of 14 runs on time; restore drill under 15 min |
| 2 | **Item facts stored, not guessed**: kind of item, audience (women / men / unisex / kids), picture; incomplete items never shown | Audit C2, C3, finding 4; goal S3 | No women's items in a man's picks, every card has a photo | M | High | 0 wrong-audience picks; share of shown items complete = 100% |
| 3 | **Read twice a day, judge once**: verdicts stored after each run, "read twice" on the same day | Audit B3, D1, D2; goal S4; 01 "buy now right 8 of 10" | Picks arrive the same morning; pages open in under 1 s | M | High | Page complete < 1 s on phone; buy-now confirmed same day |
| 4 | **Cut to the journey**: delete what "What we stop doing" marks; split the CLI | Audit A4, E1, E2, E5; goal S6 | Indirect: fewer things that break | M | High | App code below ~14,000 lines; every running source has a test and a schedule |
| 5 | **Sign-in for friends**: email sign-in link, own profile, Temo-only admin | Audit F2, S5; 01 Target user (friends first) | A friend can use it alone and nobody sees their data | M | High | 3 of 3 friends signed in without Temo's help |
| 6 | **Parked (2026-12-25).** **Daily pick email** (if Temo picks email): only when a pick exists, one pick per block, links to the pick page, one-tap "Not for me" | Channel section [M25]; MISSION.md daily email; audit B4 | Picks reach the friend where they already read | S-M | Medium | Weekly use: every friend, 4 weeks in a row |
| 7 | **Size in stock per pick**: judge the person's size per variant, not per brand | Audit finding 4; returns are mostly size [M20]; a return through a forwarder is rarely possible | No pick in a size that's sold out or wrong | M | High | Picks where their size is in stock = 100% |
| 8 | **Sale emails back** through the shared app Gmail (Temo creates it and subscribes) | Audit A3; decided 2026-12-16; 16 of 50 shops is thin (A1) | More brands covered, especially women's | M | Medium | Catalogue brands with a price in the last 7 days |
| 9 | **Outcome taps and savings**: "Bought it", "Fits?", "Worn 3+ times?", and a monthly "you saved X GEL" email | 01 Success: money saved, bought and worn; Indyx cost per wear [M21] | They see what the app saved them | S-M | Medium | Each friend sees their own GEL total; bought-and-worn share |
| 10 | **Wardrobe gaps in two minutes**: pick slots to fill from a short list, owned items optional | Reddit lesson [M23]; Cladwell gap list [M31]; MISSION "plan the wardrobe" | Picks fill real gaps instead of adding more of the same | M | Medium | Quiz + gaps finished in under 10 min; picks that fill a gap |
| 11 | **GEL at the door, confirmed**: forwarder rate from their own page, 300 GEL rule, 18% VAT, 20 GEL fee, and the 3 GEL/kg clothing fee once a forwarder confirms it | 01 rules that shape landed cost [M6][M8][M9][M10]; **open question** | They know the real cost before buying | S | Low until the fee is confirmed | GEL estimate within 5% of the forwarder's bill on real parcels |

**The first specs** cover items 1-5, in order, after UX research and the design system are approved: home with
backups (1), the data pipeline (2 and 3 together), the cut (4), sign-in (5). Items 1-4 match the audit's rebuild
direction phases 1-3; 5 is phase 4. Item 6 (pick email) is parked with the channel question.

### Later (not in the next 3 months)

- **Forwarders in one place**: declare and track parcels across forwarders. Real gap [M41][M42], but big, and the
  forwarders' own systems first need a look for an official way in. Spring 2027 at the earliest (MISSION.md Stage 4).
- **Public Facebook and Instagram page** with the best verified deals and the guides, at the "public" stage.
- **Women's coverage**: most blocked or unread shops are women's brands (audit A1); the shared Gmail (item 8) is the
  first step, more needs research.
- **Reapply to affiliate networks** with user numbers, and show any commission on every pick without changing a
  verdict (Honey lesson [M37]).
- **Paid tier**: ask each friend at the end of February "would you pay 10 GEL a month?" (01, Guess at a price).
- **Armenia**, then the region; Telegram may matter there (Guess).
- **Phone app and push**: only after the web journey keeps friends for a month.

## Release stages

| Stage | Who | Needs from the backlog | Done when |
| --- | --- | --- | --- |
| **Friends** (by end of February 2027) | Temo + 2-3 friends Temo sets up | 1, 2, 3, 4, 5, 6, 7, and 9 at least "Bought it"; 8 if the Gmail is ready | 3 of 3 friends activated within 7 days, weekly use 4 weeks in a row, buy-now right 8 of 10 (01 Success) |
| **First outside user** | Someone Temo did not set up | Friends + 10 + 11, a privacy page, sign-up and quiz without help | One person Temo didn't set up uses it weekly for a month |
| **Public** | Anyone in Georgia | Outside user + the Facebook/Instagram page, better coverage (8 and women's shops) | Followers and weekly users grow without Temo inviting them; a second affiliate network accepts |

## Changes this makes to other docs (after Temo approves)

- MISSION.md Roadmap Stage 1 ("public Telegram deals channel") and the Next up list are replaced by this backlog and
  the channel decision.
- docs/discovery/README.md: mark 02 as approved (left out of this pull request so it does not clash with PR 15).
- The app audit's rebuild direction is finished from items 1-6.

## What I could not find

- Whether the 3 GEL/kg clothing clearance fee applies to personal parcels over 300 GEL [M10]: ask a forwarder.
- How often Georgians in their 30s read email, or which channel friends prefer: ask them in week one.
- A second Georgian source on Telegram use (01 had one survey).
- Whether any Georgian forwarder offers an official way for an app to read parcel status (needed for "Later").
