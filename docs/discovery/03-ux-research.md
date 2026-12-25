# UX research

Status: Approved (Temo merged PR 17, 2026-12-23) · Builds on: [01-market.md](01-market.md) (approved 2026-12-23) and [02-product.md](02-product.md)
(approved 2026-12-23) · Researched: 2026-12-23 · Agent: ux-research

References: **[M12]** is source 12 in 01-market.md, **[U3]** is source 3 at the end of this file, "backlog 5" is item 5
in 02-product.md. "Assumption" marks something about users that no source shows.

## Summary for Temo

1. **The look is close; trust is not.** On desktop the app already reads like a calm fashion shop. The problems
   that matter are about trust: the item page strikes through the shop's "was £225" while its own history says the
   usual price is £45, and it offers a collar size 17.5 to a person whose size is M. Those two break the promise
   "a deal you can trust in your size".
2. **Three people to design for**: the careful importer (you), a friend who wants to dress better and buy less,
   and later a deal sceptic who finds us on Facebook. All three want one answer, not a shop window.
3. **The top job** is "tell me if this price is really low, in my size, so I can buy without regret". It is the most
   important and the worst served: shops' "was" prices mislead and no app judges price, size and wardrobe together.
4. **15 problems in the app**, 2 at severity 4 (price shown against the shop's "was" price; no way for a friend to
   reach or use the app alone), 5 at severity 3. One crash: My wardrobe once showed a developer error page right
   after saving the quiz.
5. **Seven rules** for every screen from now on, for example: say one answer first, stay quiet unless it's really
   worth it, use our own price history and never the shop's "was", and no pick unless it's in your size.

The channel question (email, Telegram or Messenger) changes only a few findings; they are listed in
[Where the channel choice matters](#where-the-channel-choice-matters).

## How this was done

- **The app**: today's `main` (4b98a1a) run locally with the real price database (the `price-db` release dump of
  23 Dec 2026: 6,034 items, 13 days of prices, 11 to 23 Dec). I made two new people through the style quiz,
  Giorgi (men's) on a phone (390 px) and Nino (women's) on desktop (1440 px), and captured every screen of the core
  journey with Playwright at scale 1. Screens are in [screens/](screens/).
- **People**: you said to skip user interviews (project notes, 2026-10-24), so personas rest on public voices:
  App Store and Trustpilot reviews, a Reddit thread, deal-forum comments, surveys, and your own words from the first
  message of this project and the seven-week stylist routine [M28]. I could not open Reddit itself from this
  session (blocked); one thread was read through a mirror.
- **Reference apps**: SSENSE, Mytheresa and END. from your private captures of 24 Oct 2026
  (`design-references-kit` in project files, not in the repo); other apps from their store pages and own docs.
- **Limits**: the pick email and the Telegram message could not be shown (no email exists yet; no bot token here).
  A few shop pictures (Quince, Vince) are blocked by this session's network, so their tiles may look emptier here
  than on your PC. No accessibility (axe) run: that is QA's job per change.

## Personas

Three personas, from 01's target user (a Georgian who buys quality Western brands from abroad, 25-40, city) and the
release stages in 02 (friends, first outside user, public). Names are invented; quotes are real and linked.

### 1. Levan, the careful importer (friends stage; Temo is the real one)

| | |
| --- | --- |
| Who | 30s, Tbilisi, men's clothes, buys from US and UK brand shops a few times a season through two or three forwarders [M28]. Mid-level income (Assumption: above the 2,836 GEL average for men [M27]). |
| Goals | Buy only what is really at its low; get the size right first time; know the full cost in GEL; stop spending evenings on newsletters. |
| Frustrations | Tracking newsletters and judging sales by hand; customs rules for combined parcels; several forwarders to watch; support that loses parcels. |
| Context | Phone in the morning, desktop for research (Assumption, from the routine running every morning [M28]); under 3 hours a week of spare time (MISSION.md). |
| Real voices | "most importantly the hardes bigest problem to me to trackk incoming newslatters updates from brands identify what i want choose correct size and buy smartly things which are on real sale" (Temo, first message of this project, 2026-10-24). "I would definitely not pay full price for their stuff" (Slickdeals, J.Crew thread, Oct 2021 [U9]). "Eight days later my package is still held at customs and I have not spoken to a single human being" (USA2Georgia on Trustpilot, Aug 2026 [U3]). |
| What he needs from us | A short morning answer he can trust; the reason in one line; his size; GEL at the door. He will check the history before he believes us. |

### 2. Nino, the friend who wants to dress better (friends stage)

| | |
| --- | --- |
| Who | 25-40, Tbilisi or Batumi, women's clothes. Shops online (women 41% vs 37% overall [M5]); buys from Western brands less often than Levan and through whichever forwarder a friend uses (Assumption). |
| Goals | Look put-together with fewer, better pieces; stop buying things she doesn't wear; get help with style without a lot of effort. |
| Frustrations | Owns a lot, wears little; sale pressure leads to buys she regrets; setting up wardrobe apps takes far too long. |
| Context | Phone only (Assumption); reads Facebook daily (88% of Georgian internet users use Facebook [M25]); will give the app minutes, not hours. |
| Real voices | "I was pleasantly surprised to find out that I own a lot of clothes but I wear just a fraction of them"; "for me it must've taken almost a year"; "Getting into the habit of logging outfits each day just isn't something I managed to pick up" (r/capsulewardrobe, Mar 2024 [M23]). A stylist's test: "will it fill a gap, or is it a fleeting impulse?" (Irish Times, Feb 2026 [U5]). A psychologist on sales: "it's 80 percent off, so you end up buying it anyway" (NBC News, undated [U6]). |
| What she needs from us | A quiz she finishes in a few minutes, mostly pictures; picks that fill a named gap; women's items that are really women's; no homework. |

### 3. Dato, the deal sceptic (public stage, later)

| | |
| --- | --- |
| Who | 20s-30s, finds us through a Facebook or Instagram post (02 Release stages); already uses price trackers or comparison sites. |
| Goals | Never overpay; know the price is real before buying; fewer, better alerts. |
| Frustrations | Fake "was" prices; alerts that are not in his size or that fire for things he only looked at. |
| Context | Phone; installs and drops apps quickly (shopping apps keep 5% of users after 30 days [M29]). |
| Real voices | "it gives you price comparisons from alternative websites so you know for sure you're getting the best possible deal!" (Phia, App Store, Apr 2025 [U1]). "it would be nice to filter via size so i can only see items based off my input"; "I don't know why i get notifications for items I've simply viewed" (Lyst, App Store, 2022 and 2020 [U2]). "It is still trivial to pay a lot of money for shitty clothes." (LessWrong, "Things I learned from reddit fashion", Jan 2026 [U7]). |
| What he needs from us | Proof on the first screen: our history, a plain verdict, his size. One wrong "buy now" and he's gone (Assumption). |

## Jobs to be done

Ranked by importance to the core journey (02) and how badly today's options serve it. "Served today" covers shops,
deal apps and our current app.

| # | Job | Importance | Served today | Evidence |
| --- | --- | --- | --- | --- |
| 1 | When a sale catches my eye, I want to know if the price is really low for this item, so I can buy without regret or skip without fear of missing out. | Highest | **Badly**: shops' "was" prices mislead; Which? found 92% of Black Friday deals were the same or cheaper at other times [M19]; our app shows the shop's "was" (problem 2 below) | Temo's routine rule "near its realistic low" [M28]; Phia reviews [U1] |
| 2 | When I order from abroad, I want to know which size fits in this brand, so I don't lose money on something I can't send back. | High | **Badly**: size advice in deal apps is beta or absent [M35]; our app shows a price "at size 17.5" with no link to the person's size (problem 3) | 53% of brands name size as the top return reason [M20]; Lyst review asking to filter by size [U2] |
| 3 | When I'm about to buy, I want to know if it fills a gap in what I own, so I stop buying things I don't wear. | High | **Partly**: Cladwell's gap list [M31]; our My wardrobe plan exists but repeats one colour and once showed the wrong item (problem 6) | Reddit "wear just a fraction" [M23]; stylist's gap test [U5]; MISSION.md success line |
| 4 | When something is worth it, I want to be told without checking every day, so I don't spend my evenings on newsletters. | High | **Badly**: shop newsletters are frequent and generic; 67% of people who unsubscribe from retail email cite frequency [U4]; our app has no email and its Telegram picks never run on schedule (audit B4) | Temo's first message; Optimove: 46% have hundreds or thousands of unread marketing emails [U10] |
| 5 | When I compare with buying in Tbilisi, I want the full cost at my door in GEL, so I know whether it beats the local price. | Medium | **Partly**: our cards show "≈ X GEL in Georgia"; the new 3 GEL/kg fee is not in it [M10]; SSENSE only says "Duties calculated at checkout" (reference 1) | 01 Rules that shape landed cost; MISSION.md priority 6 |
| 6 | After I buy, I want to see every parcel across my forwarders in one place and declare it, so I stop chasing support. | High for importers, but **later** (02 backlog "Later") | **Badly**: no app covers several forwarders [M42]; one forwarder's app has 3.0 stars and "asked 4 times for invoice" [U8]; tracking numbers "often stop updating once the package enters Georgia" [U15] | Temo's first message; Trustpilot [U3] |
| 7 | After a month, I want to see what I saved and what I actually wore, so I know the app is worth it. | Medium | **Not at all** in our app (backlog 9); Indyx shows cost per wear [M21] | 01 Success table |

## Heuristic review of the current app

Each problem has a severity from Nielsen's scale: **4** stops the user or breaks trust, **3** major, **2** minor,
**1** cosmetic. Heuristic numbers: H1 visibility of status, H2 match with the real world, H3 user control,
H4 consistency, H5 error prevention, H6 recognition over recall, H7 flexibility, H8 minimal design, H9 error
recovery, H10 help. "V" is visual quality.

### The journey as captured

| Step | Screen | Phone | Desktop |
| --- | --- | --- | --- |
| First visit | Today (no profile) | [01](screens/01-today-first-visit-phone.jpg) | [01](screens/01-today-first-visit-desktop.jpg) |
| Quiz 1 | About you | [02](screens/02-quiz-1-about-you-phone.jpg) | [02](screens/02-quiz-1-about-you-desktop.jpg) |
| Quiz 2 | Outfits, one at a time | [03](screens/03-quiz-2-outfit-phone.jpg) | [03](screens/03-quiz-2-outfit-desktop.jpg) |
| Quiz 3 | Brands and colours | [04](screens/04-quiz-3-brands-phone.jpg), [05](screens/05-quiz-3-brands-picked-phone.jpg) | [04](screens/04-quiz-3-brands-desktop.jpg), [05](screens/05-quiz-3-brands-picked-desktop.jpg) |
| Quiz 4 | Last details | [06](screens/06-quiz-4-details-phone.jpg) | [06](screens/06-quiz-4-details-desktop.jpg) |
| Quiz 5 | Your style | [07](screens/07-quiz-5-your-style-phone.jpg) | [07](screens/07-quiz-5-your-style-desktop.jpg) |
| Saved | My style | [08](screens/08-quiz-saved-my-style-phone.jpg) | [08](screens/08-quiz-saved-my-style-desktop.jpg) |
| Morning | Today (profile, nothing yet) | [09](screens/09-today-person-phone.jpg) | [09](screens/09-today-person-desktop.jpg) |
| Browse | Deals (person) | [10](screens/10-deals-person-phone.jpg) | [10](screens/10-deals-person-desktop.jpg) |
| Pick page | Item | [11](screens/11-item-phone.jpg) | [11](screens/11-item-desktop.jpg) |
| Plan | My wardrobe | [12](screens/12-wardrobe-phone.jpg) | [12](screens/12-wardrobe-desktop.jpg), crash [12b](screens/12b-wardrobe-crash-desktop.jpg) |
| Sizes | My sizes | [13](screens/13-my-sizes-phone.jpg) | [13](screens/13-my-sizes-desktop.jpg) |
| Visitor | Deals (no profile) | [14](screens/14-deals-visitor-phone.jpg) | [14](screens/14-deals-visitor-desktop.jpg) |

Not captured: the pick email (does not exist), the Telegram pick (no bot here), the extension popup (not in the core
journey). `/picks` only redirects to Today.

### What already works (keep it)

- **First visit is clear.** One headline, one line, one button ("Take the style quiz", "2 minutes") beside outfit
  photos (01). Matches DESIGN.md's Today rule.
- **The outfit step is fast.** One photo, two big buttons, "Outfit 1 of 11" (03). Eleven taps, no typing.
- **Honest empty states.** "Nothing to buy yet. Your first picks come around 25 December." (09) and "Not at a real
  low yet" on wardrobe cards (12) say what is happening instead of faking a deal.
- **My style reads at a glance**: photos of chosen outfits, loved brands, colours, sizes, each with "Change" (08).
- **Desktop already has the calm, editorial feel** of the references: warm ground, serif headings, big pictures,
  hairlines, no boxes (10 desktop, 12 desktop).

### Problems, worst first

| # | Sev | Screen | Heuristic | What happens (evidence) | Direction |
| --- | --- | --- | --- | --- | --- |
| 1 | 4 | All | H3, H5 | A friend can't reach or use the app alone: it runs only on a PC, has no sign-in, and the person is chosen by `?person=ID` or the "For" picker, so anyone can open anyone's style and deals (10 desktop shows "For: Nino"). Known from the audit (F1, F2). | Backlog 1 and 5. Each person sees only their own screens; no "For" picker for friends. |
| 2 | 4 | Item, Deals, Today | H2, H4 | The card and item page strike through the shop's "was" price: "£45 ~~£225~~" (10, 11). The same item page says **Usual £45, Lowest £45**: it has cost £45 on all 12 days we watched (database, item 4513). The screen shows an 80% saving our own history does not support. Breaks DESIGN.md ("a saving only against the item's own usual price") and CLAUDE.md ("a wrong price is worse than no price"). | Show only our own usual price. If the shop's "was" disagrees, say it plainly: "The shop says £225. It has been £45 for 12 days." Treat as the "Not a real sale" signal. |
| 3 | 3 | Item, Deals, Today | H2, H5 | Size: the item page says "Size at this price 17.5" (a collar size) to Giorgi, whose usual top size is M (11 phone). Deal cards for a person show no size at all (10), though DESIGN.md says every item shows "Your size: M" or says we don't know. | Backlog 7: judge per size in stock; every card for a person says "Your size M: in stock" or "Not in your size", and a pick needs the first. |
| 4 | 3 | My wardrobe | H9 | Right after saving Nino's quiz, My wardrobe showed the developer error page: `NullReferenceException` at `Wardrobe.razor` line 68 (`plan.NextLine`), and the log has an `ObjectDisposedException` on `CatalogDbContext` (12b). It did not happen again in 12 reloads. In production the visitor would get the plain error page. | A bug fix with a test (CLAUDE.md allows small fixes for wrong data; this one needs Temo's call during the freeze). Flagged here for the audit. |
| 5 | 3 | My wardrobe | H2, V | The plan repeats the first loved colour for every gap: "a navy coat, a navy knit, then a pair of navy trousers" (Giorgi, 12 phone); "a beige coat, a beige knit, then a pair of beige trousers" (Nino, 12 desktop). Giorgi's "Navy knit" card shows **trousers**; all three cards are from one brand (Sunspel). A stylist who suggests three navy pieces from one shop looks like a bug. | Backlog 10: gaps chosen by the person from a short list; each card's photo must be the kind it names; colours that go together, not one colour. |
| 6 | 3 | Quiz 3, Quiz 5, My style | H4, H6, V | Brands are half photos and half chips: 14 brands get a product photo, 23 get a small name chip (05). Some photos misrepresent the brand for the person: Sunspel is shown as underwear briefs, to Giorgi and in Nino's "Brands for you" (07 desktop); A.P.C. as a plaid bag. In "Brands for you", 6 of 8 tiles for Giorgi are a grey letter (07 phone). "Once to love, twice for not me" is a hidden three-state tap. | One representation for every brand (a photo of a typical piece for the person's audience, chosen by hand), or names only. Separate "Love" and "Not me" taps. |
| 7 | 3 | Today, Deals, Quiz | V, H1 | 1,314 of 6,034 items (22%) have no picture in the database: 542 of 624 Quince, all Arc'teryx (302), Red Wing (191) and Uniqlo (152). They show as a big grey letter ("Q" in 01, 09). Clothes are bought by the picture. | Backlog 2: an item without a picture is never shown to a shopper. |
| 8 | 2 | Deals | H8, H1 | On a phone the tab row runs off the screen: "Too new to judge 81" is cut at the right edge, next to three disabled tabs that each say 0 (10 phone). Below, 24 cards each with two stacked buttons make a 6,906 px page; the first five are near-identical Hilditch & Key shirts. Deals for Nino counts 1,262 items "too new". | Backlog "Deals becomes Watching": the person's own few items and why each is "wait". Hide empty tabs; one-line buttons or none. |
| 9 | 2 | Quiz 4, Quiz 5 | H1, H6 | Step 4 opens with five "want" chips already chosen and doesn't say why (06). Size fields show grey examples ("L", "W32 L32", "EU 44") that look like answers. Step 5 shows 26 style-word chips in three states (on, off, struck through); Giorgi's result turned on "Sport" and "Athleisure" though his loved brands are Sunspel, A.P.C., Todd Snyder and Barbour (07). | Say "We picked these from your outfits"; label examples "e.g."; show the 3-5 words that matter, not 26. |
| 10 | 2 | Today, Deals | H4 | Prices mix currencies and the GEL line is missing for some: "86.99 AUD ~~289.95 AUD~~" for GANT with no "≈ GEL" (01, 09), next to $ and £ cards that have it. | Every card ends in GEL at the door (backlog 11); the shop's currency is secondary or on the item page. |
| 11 | 2 | Item | H2, H8 | The price chart is one flat line with dates only (11). The delivered-cost text is a 40-word sentence; "+ 10 GEL fees" is not explained, and the 3 GEL/kg clothing fee from 25 Nov 2026 is missing [M10]. The breadcrumb reads "DEALS/CONTEMPORARY FIT…" with no space. | Chart only when the price moved; the cost as a short sum (item, shipping, fees, VAT) one tap down; fee added once a forwarder confirms it (backlog 11). |
| 12 | 2 | Today (profile) | H2 | With nothing to buy, "On sale at the shops" shows sunglasses and sneakers to Giorgi, whose profile wants knitwear, shirts, outerwear, denim and activewear (09, 06). | Filter by what the person wants, not only by brand style. |
| 13 | 2 | My sizes | H8, H4 | A 61-word intro, then a six-field form whose grey "Save fit" and "Suggest a size" buttons look disabled (13). Usual sizes duplicate the quiz. | 02 already folds this page into the pick's "Fits?" tap and the profile. |
| 14 | 2 | Deals, Today | H1 | Speed: Deals took 1.4-2.6 s and Today about 1.0-1.3 s to finish loading locally, with only 13 days of prices (Playwright, 23 Dec). Backlog 3's target is under 1 s on a phone. | Backlog 3: verdicts stored after each run, pages read them. |
| 15 | 1 | All | H8, H5 | The footer shows "Admin" to everyone, and "Style quiz" twice (menu and footer) (01). | Admin only for Temo after sign-in (backlog 5). |

## Reference apps

What makes each feel high-end, measured on Temo's captures where we have them (phone captures are 390 px wide at
double density, so sizes below are halved), otherwise from the listing or the company's own page. Nothing from them
is copied into the repo.

### Look

**1. SSENSE** (phone and desktop product and listing pages, captured 24 Oct 2026 [U11])
- **One typeface, one weight, two sizes.** Brand, name and price are plain sans text of about 15 px, the brand in
  capitals. No bold, no colour, no badges on the cards.
- **The picture is the page.** On the phone product page the photo takes about 60% of the first screen; models on
  the same light ground in the same pose, so a grid looks like one set.
- **Few words**: three short lines per card. The weak spot: the price line says only "Duties calculated at
  checkout".
- **For us**: one type size for card text; the same ground behind every product photo; and beat them on cost by
  saying the GEL total.

**2. Mytheresa** (desktop product page with delivery open, 24 Oct 2026 [U11])
- **One plain sentence under the price**: "Incl. duties, excl. taxes and shipping costs. No extra import fees on
  delivery."
- **Detail one tap down**: Product details, Size & fit, Delivery & returns as closed hairline rows; "Size Guide"
  sits beside the size picker.
- **For us**: the GEL sentence under the price, the sum and the method behind a closed row.

**3. END.** (phone product page and listing, 24 Oct 2026 [U11])
- **Every product on the same warm grey tile, edge to edge** on the phone; colour options shown as small photos, not
  words.
- **Space instead of lines**: brand, name and price as three lines with wide gaps.
- **What to avoid**: a floating "I'm looking for…" chat button covers the size selector on the phone capture.
- **For us**: one tile colour for all photos (our cards mix white, grey and ivory grounds today, see 10); never
  float anything over the answer.

**4. Monzo** (writing principles, read 23 Dec 2026 [U12])
- A bank that feels premium through **words**: "Straightforward kindness" ("We go out of our way to make complex
  things simple"); humour only "sparingly", so "people feel part of the joke, not the target of it".
- **For us**: money and customs rules in plain words; no jokes on a price.

### Behaviour

**5. Google Shopping price insights** (help page, read 23 Dec 2026 [U13])
- **One word against a range**: the price is "low", "typical" or "high" for this product, and "30-day low" on
  results. It says openly that this "doesn't predict how a price may change in the future".
- **For us**: our verdict words against our own range, and honesty about what we don't know ("needs a year of
  prices", already on the item page).

**6. Phia** (App Store, 4.8 from 23K ratings [U1])
- **The user's own question as the product**: "Should I buy this?" and the promise "Never Overpay Again".
  Reviews praise certainty ("so you know for sure").
- **For us**: answer "buy now or wait" in those words, first.

**7. Lyst** (App Store, 4.8 from 85K ratings [U2])
- **Alerts from what you saved**, sent when a saved item drops; but users complain about alerts "for items I've
  simply viewed" and ask to "filter via size".
- **For us**: alert only on stated intent (style, gap, size), never on browsing.

**8. Cladwell and Indyx** (App Store listings [M31][M21])
- **The gap list** (Cladwell: a shopping list of what the capsule is missing) and **cost per wear** (Indyx) make the
  wardrobe the reason to buy.
- **What to avoid**: Cladwell's "I lost all my outfit history"; Indyx's paywall on basic stats ("very excessive").
- **For us**: the gap is the centre of the plan; a person's history is never lost or locked.

Research behind the alert rules: Nielsen Norman Group's push notification guidance says notifications "annoy users
when they are irrelevant", to combine bursts of more than five, and to let users switch them off easily [U14].

## UX principles for Wearworth

Seven rules that decide arguments. Each comes from a finding above.

1. **One answer first.** Every screen and message opens with the answer to "should I buy something today?": buy
   now, wait, or nothing. *Do*: "Nothing worth buying today. We'll tell you when there is." *Don't*: a grid of 81
   items "too new to judge" (problem 8).
2. **Quiet unless it's really worth it.** We speak only when price, style, size and a gap all say yes; at most one
   message a day; nothing for items someone only looked at. *Do*: no pick, no message. *Don't*: a daily digest "to
   stay in touch" (67% unsubscribe over frequency [U4]; Lyst review [U2]; NN/g [U14]).
3. **Our numbers, never the shop's.** A saving is against our own usual price; the shop's "was" is shown only to
   call it out. *Do*: "£45, its usual price. The shop's '£225' was never charged while we watched." *Don't*: "£45
   ~~£225~~" (problem 2; Which? [M19]).
4. **Your size, or it isn't a pick.** *Do*: "Your size M: in stock." *Don't*: a price "at size 17.5" for an M
   (problem 3; returns through a forwarder are rarely possible [M20]).
5. **Pictures carry, words confirm.** Every item shown has a real photo on the same ground; the photo matches the
   words. *Do*: a navy knit card shows a navy knit. *Don't*: grey letters or a pair of trousers labelled "knit"
   (problems 5, 6, 7; SSENSE, END.).
6. **Minutes, not months.** Setup in under 10 minutes, mostly taps on pictures; ask for gaps, not for a full
   inventory; every question visibly changes the picks. *Do*: "Pick 3 things your wardrobe needs." *Don't*: a form
   for every item owned (Reddit "almost a year" [M23]).
7. **The full cost in one sentence.** GEL at the door under every price, the sum one tap down. *Do*: "≈ 177 GEL at
   your door." *Don't*: "Duties calculated at checkout" (SSENSE) or a 40-word paragraph (problem 11).

## Where the channel choice matters

The channel decision (email, Telegram or Facebook Messenger) is still open with Temo. Most findings hold for any
channel; these change:

- **Principle 2 (quiet) gets harder with email.** People prefer email but are tired of it: 60% of higher-income US
  consumers name it their preferred marketing channel, while 46% have hundreds or thousands of unread marketing
  emails [U10]. A pick email must not look like a shop newsletter: plain sender name, one pick, the photo, the
  answer in the subject line. Telegram or Messenger messages are read more directly (Assumption: no Georgian data).
- **Messenger can't follow principle 2 for free.** Meta allows a free reply only within 24 hours of the user's
  last message (02, Channel). Picks would be late or cost money, so the morning moment in the journey breaks.
- **Telegram reaches fewer friends** (7% of Georgian internet users [M25]), so Nino is less likely to have it.
- **Outcome taps** ("Bought it", "Not for me", "Fits?") are one tap on Telegram buttons; in email they must be links
  that open a page that already shows the result, without signing in again.

## What I could not find

- Georgian users' own words about buying clothes from abroad: forwarder reviews talk about parcels, not about style,
  size or sales. Facebook groups, where Georgians likely discuss this (Assumption), can't be read from here.
- Any study of how people in Georgia read email or Telegram day to day.
- A second, more recent Reddit thread on fake sales in menswear (Reddit is blocked from this session).
- How the pick email or Telegram message looks on a phone: neither could be rendered here.

## Sources

All read on 2026-12-23 unless noted.

1. Apple App Store (US), "Phia: Shop Smarter, Save Money", reviews dated Apr and Aug 2025.
   https://apps.apple.com/us/app/phia-shop-smarter-save-money/id6739351340
2. Apple App Store, "Lyst: Shop Fashion Brands", reviews dated Oct 2020, Oct 2022, Aug 2024.
   https://apps.apple.com/app/apple-store/id597940518
3. Trustpilot, USA2Georgia reviews (2.4 from 20 reviews), reviews dated 2025-2026.
   https://www.trustpilot.com/review/usa2georgia.com
4. Litmus (Validity), "Why Your Best Marketing Channel Is Driving Customers Away", 12 Jun 2025; Dynata survey of
   1,000 US adults, Apr 2025. https://www.litmus.com/blog/why-your-best-marketing-channel-is-driving-customers-away
5. Corina Gaffey, "Stylist Corina Gaffey: A fashion app changed the way I dress", The Irish Times, 9 Feb 2026.
   https://www.irishtimes.com/life-style/fashion/2026/02/09/how-a-fashion-app-changed-the-way-i-dress/
6. Herb Weisbaum, "Why Do We Keep Buying Things We Never Wear?", NBC News (date not shown).
   https://www.nbcnews.com/business/consumer/why-do-we-keep-buying-things-we-never-wear-n682516
7. Elizabeth, "Things I learned from reddit fashion", LessWrong, 27 Jan 2026.
   https://www.lesswrong.com/posts/YFqRrmbuB5sJvnFyu/things-i-learned-from-reddit-fashion
8. Apple App Store (US), "USA2GEORGIA" (3.0 from 279 ratings), reviews dated 2020-2023.
   https://apps.apple.com/us/app/usa2georgia/id1461461537
9. Slickdeals, "J.Crew extra 60% off on already reduced sale items", comments 8-9 Oct 2021.
   https://slickdeals.net/f/15321391-j-crew-extra-60-off-on-already-reduced-sale-items-plus-addi-15-off-men-s-from-7-chinos-20-women-s-tops-from-7-f-s-for-rewards-members-on-all-orders
10. EMARKETER, "Email is consumers' top marketing channel, but inbox fatigue threatens ROI", 6 Mar 2026, citing the
    Optimove Insights Marketing Fatigue Report 2026 (sample not stated).
    https://www.emarketer.com/content/email-consumers-top-marketing-channel-inbox-fatigue-threatens-roi
11. Temo's private design captures of SSENSE, Mytheresa and END., 24 Oct 2026: project files
    `design-references-kit/design_references/` (manifest.json). Not in the repo.
12. Monzo, "Monzo Writing Principles". https://monzo.com/tone-of-voice/
13. Google, "Get price insights" (Google Shopping help). https://support.google.com/faqs/answer/10675605
14. Alita Kendrick, push notification guidelines, Nielsen Norman Group,
    18 Nov 2018. https://www.nngroup.com/articles/push-notification/
15. Georgia Expats, "Shipping & Receiving Packages in Georgia" (Feb 2026), for declaration and tracking pains.
    https://georgiaexpats.pages.dev/guides/shipping-and-packages
