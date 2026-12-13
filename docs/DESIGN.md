# Design

How Wearworth looks and reads, on the website, in the browser extension and in Telegram. Every screen follows this
file. Chosen by Temo on 2026-12-12 from the [UX review](UX-REVIEW.md): the calm stylist look (direction A) with the
price bar and price chart from direction B.

**Base template.** The web app is built on [Atelier Kō](https://github.com/xocothemes/atelier-ko) (MIT, notice in
`THIRD-PARTY-NOTICES.md`): its shell, sticky header with a numbered phone menu, small-capital labels, ink buttons
with a green wipe, square chips, 4:5 product cards with a hairline that turns green, hairline spec rows and the
picture-left, sticky-column product page. Its Tailwind classes were translated by hand into `app.css` (no Node
build), and its fonts and colours replaced by the ones below.

## The idea

A stylist, not a spreadsheet. Each screen answers one question, in this order: **what is it, should I buy it, and
why.** The reasoning (price history, style, size) is there when you want it, one tap down.

The references are editorial fashion shops: SSENSE and Mytheresa (private captures in the project's
`design-references-kit`; never copy their logos, text or photos). What we take from them:

- The product picture does the talking: large, on a quiet ground, no frame or shadow around it.
- Small, plain type under the picture: brand, name, price. No decoration.
- A lot of space between items instead of lines and boxes.
- Delivery and price facts stated in one plain sentence under the price.

What we add that they don't have: **one verdict and one reason per item**, and the price history drawn simply.

## Tokens

| Token | Value | Use |
| --- | --- | --- |
| `--bg` | `#F7F4EE` | Page ground (warm ivory). |
| `--surface` | `#FFFFFF` | Forms, panels, the extension's cards. Product tiles sit on `--tile`. |
| `--tile` | `#EFEBE3` | Behind product pictures and picture placeholders. |
| `--ink` | `#191B1A` | Text, primary buttons. |
| `--muted` | `#5C605D` | Secondary text. Passes 4.5:1 on `--bg`. |
| `--line` | `#E4DFD5` | Hairlines and input borders. |
| `--accent` | `#176B4D` | "Buy now", links, the price bar's low end, focus ring. |
| `--accent-soft` | `#DCEFE6` | Behind the "Buy now" tag. |
| `--warn` | `#7A4E08` / soft `#F6E7CC` | "Wait". |
| `--bad` | `#9C2F27` / soft `#F4D9D6` | "Not a real sale", errors. |
| `--quiet-soft` | `#ECE8E0` | "Still learning", "Checking again". |

Verdict colours are always paired with a word, never colour alone.

**Type.** Headings in **Fraunces** (500), body in **Inter** (400, 500, 600). Loaded from Google Fonts with system
fallbacks (`Georgia, serif` and `system-ui, sans-serif`), so the app still reads well offline.

| Role | Size / line height |
| --- | --- |
| Page title | Fraunces 40/44 (32/36 on phones) |
| Section title | Fraunces 24/32 |
| Item name | Fraunces 20/26 |
| Body | Inter 15/24 |
| Small, labels | Inter 13/20; labels uppercase with 0.08em letter spacing |
| Price | Inter 600, 22/28 on cards, 32/40 on the item page |

Prices use tabular figures.

**Spacing.** An 8 px grid: every margin, padding and gap is 4, 8, 16, 24, 32, 48 or 64 px. Page side padding is
24 px on phones and 40 px from 768 px up; content is at most 1200 px wide. Cards in a grid are 24 px apart.

**Shape.** Square corners everywhere (`--radius: 0`, from the template); sections are separated by 1 px hairlines,
not boxes. No shadows, no coloured left borders. Content is up to 1280 px wide with a 24/40 px gutter.

**Touch.** Every button and link that acts is at least 44 px tall.

## Words

- Say the result, then the reason: "Lowest price in 90 days", not "Real discount: 42%".
- No machinery on the shopper's screens: no "collector", "Awin feed", CLI commands, config keys or scores out of 10.
  Those live on the admin pages.
- Verdict names: **Buy now**, **Wait**, **Checking again** (seen once, needs a second read), **Still learning**
  (under two weeks of prices), **Not a real sale**.
- Headings are statements ("Worth buying today"), not questions.
- Every item shows the size we think fits ("Your size: M") or says we don't know it yet.

## Pieces

**Deal card.** Picture tile (4:5) with the verdict tag in its top-left corner; under it the brand in small caps,
the name in Fraunces, the price with "usually X" and "save Y" beside it (a saving only against the item's own usual price), one "why" line in the verdict colour
(for a person: price, size and wardrobe in one sentence, e.g. "Matches its lowest price in 32 days, in your size L,
and it goes with your navy chinos. Fills a gap: your second shirt of 3."), and "≈ X GEL in Georgia" with shipping,
fees and VAT added (hover for the sum). For a person, "Love it" / "Not for me" buttons: taps nudge that brand's picks
and hide the item; tapping again takes it back. The whole card links to the item page; "View at shop" is the only button. No
picture: the tile shows the brand's initial on `--tile`.

**Price bar** (from direction B). A thin bar from the lowest price we've seen (left, green) to the usual price
(right); a dark mark shows today's price. Under it: "low $X" and "usual $Y". Used on the item page and in the
extension. Shown only once there are at least two days of prices.

**Price chart** (from direction B). The daily lowest price as one dark step line over the last 90 days and a green
dot on today. Dates at the ends only; the usual price is on the price bar above it. Plain SVG drawn on the server, no chart library.

**Verdict tag.** A rounded label: soft background, dark text of the same hue, one word or two.

**Status panel** ("What Wearworth is doing"). Four figures on hairlines (shops giving prices of those set up, items
watched, prices read today, days of price history of the 15 needed) and one plain sentence from `WatchStatus.Summary`:
nothing read yet, last read on a past day, or when the first verdicts can come. On Today and Deals, so an empty page
always says what is happening and what comes next.

**Navigation.** Six links for the shopper: **Today**, **Deals**, **My style**, **My wardrobe**, **My sizes**, **Style quiz**, and the
person's name on the right (whose screens these are). The operator pages (data quality, catalogue, jobs) sit under **Admin**,
a quiet link in the footer. On phones the links stay on one scrolling row under the logo.

## Screens

- **Today** (`/`). **Purpose:** answer "is anything worth buying for me today?" within five seconds, on a phone.
  **What the user does:** a first visitor understands the promise and starts the quiz; a person looks at today's few
  picks and opens one, or learns that nothing is worth it and when that can change. **Done when:** the answer is the
  first thing on the screen in every state, and every state has one clear next step. Rendered on the server and
  streamed (no live connection), so it shows at once and works without JavaScript. **Rule (Temo, 2026-12-13): no
  line or number a first-time visitor wouldn't read or understand.** Photos and layout carry the page; each block has a
  heading and at most one short line. No status figures, step lists, explanations of the method or "why not" lists here.
  Today's cards are short ("glance"): picture, brand, name in two lines at most, price with the earlier price struck
  through, one green line for a pick ("Lowest in 31 days · size M"), and "≈ X GEL in Georgia". No tag on items still
  being checked: the heading says so. States:
  - **Loading:** date, "Today", "Loading…" and three quiet card shapes.
  - **Didn't load:** "Today's prices didn't load", one line, "Try again".
  - **No profile yet:** headline, one line, "Take the style quiz" · "2 minutes", beside one tall and two stacked
    outfit photos (above the text on phones); then the deals block.
  - **Profile, nothing today:** "Nothing to buy yet" + when the first picks come, or "Nothing to buy today"; the deals
    block; "Your next buys".
  - **Picks:** "Worth buying today" + how many; the strongest six (at most two per brand, no name twice), "Show all N"
    (`?all=1`, up to 24); "Your next buys"; "Worth waiting for"; the Telegram link once a bot exists.
  - **The deals block** (no picks): "Today's best deals" (verified "buy now", photos first, two per brand at most), or
    "On sale at the shops" (marked down by the shop, still too new to judge, one per brand, style-filtered), or
    "No deals today".
- **Deals** (`/deals`). **Purpose:** the full shop window behind Today: every sale we watch, sorted by whether the
  price is really low, so a shopper sees at a glance what to trust. Stories and acceptance criteria agreed with Temo
  on 2026-12-13 ([doc](https://claude.ai/artifact/5MjCLU8pSKiEzxcNWAfmyC)). "Deals" and one line; four tabs with counts
  in plain words (**Buy now**, **Wait**, **Too new to judge** = checking again + still learning, **Not a real sale**),
  opening on the first with anything; one short line under the tabs; glance cards, pictures first, 24 then "Show more".
  For a person: nothing their style rules out, their size on the card, "Love it" / "Not for me" (44 px). For a visitor
  with no profile: an **All / Women / Men** switch (brand audience + title and address words, A.P.C. "(W)", Barbour's
  L/M product codes). States: loading (card shapes, streamed), didn't load (retry), nothing yet, list.
- **Item** (`/items/{id}`): picture, name, price, verdict and reason, then the price bar, the price chart and three
  facts (lowest, usual, days watched), "Delivered to Georgia" with the sum spelled out, a plain line that a brand's
  sale season needs a year of prices, and "View at shop".
- **Style quiz** (`/quiz`, `/quiz/new`, `/quiz/{id}`). **Purpose:** a first-time visitor finishes it in about two
  minutes on a phone, mostly tapping pictures, and ends on "yes, that's me", because every pick follows it. Stories
  agreed with Temo on 2026-12-13. Five steps, each a heading and at most one short line, under a thin bar and "2 of 5":
  **About you** (name, Men's / Women's / Both as big buttons, optional goal; a name already taken is said at Start);
  **Outfits** one at a time (photo, one style word, "Not me" / "I'd wear it", "Outfit 3 of 11", Back, Skip the rest; 11
  Pexels photos per audience in `wwwroot/looks`; photo and buttons fit a 390×844 phone); **Brands and colours** (brands
  with a product photo as photo + name tiles, the rest as one row of name chips; tap love, again not me, again clear;
  colour swatches); **Last details** (want / never chips, optional "never" words, three size fields in a row); **Your
  style** ("You lean X and Y", liked outfits, style words to fix, "Brands for you" as 8 photo tiles, no reasons or
  scores; Save opens My style with "Saved."). Live connection, not prerendered (taps only); states: loading (picture
  shapes; with JavaScript off it says the quiz needs it), didn't load (Try again), no such person (start a new quiz),
  save failed (answers kept, message). My style's `?step=looks|pieces|buy|sizes|review` opens one part (buy and sizes
  both open Last details) with Cancel and Save.
- **My style** (`/style`). **Purpose:** let a person say "yes, that's me" in five seconds and fix one wrong thing in
  under 30 seconds, because every pick follows it. Stories agreed with Temo on 2026-12-13. One person's board at a
  time ("For" switch as on Deals, "Add a person" quiet): "Temo's style" and "Leans X and Y." with "Change"; then, only
  when filled, Outfits you'd wear (photos), Brands you love (a product photo for their audience, or the initial),
  Colours (swatches), What you're after (goal, wanted kinds, "Never …"), Usual sizes (one line). Each part's "Change"
  opens just that quiz step (`/quiz/{id}?step=looks|pieces|buy|sizes|review`; outfits as a grid to tap, outfits and
  brands go on to the style words), then Save returns with "Saved.". Empty parts are one "Add …" line, no filler.
  Streamed; states: loading (picture shapes), didn't load (Try again), no profile (photo block and quiz button), board.
- **My wardrobe** (`/wardrobe`). **Purpose:** know your next buy in five seconds and add a piece in two taps, so deals
  only fill real gaps ("I stopped buying things I don't wear"). Stories agreed with Temo on 2026-12-13. "Temo's wardrobe"
  and one line ("Next: a navy coat, a pair of boots, then a navy jacket.", or "Your wardrobe is covered…"), "For"
  switch. **Buy next**: three picture cards, one per gap, with one line why; a "buy now" that fills it (tag, price,
  GEL), else a photo of something we watch of that kind, "Not at a real low yet"; the card names the colour only when
  the photo is that colour. **What you own**: only kinds you own, "2 of 3" or "Enough", Remove (44 px); missing kinds in
  one quiet line. **Add**: kind chips and colour swatches are radio buttons, name and brand optional; plain POST forms
  (`WardrobeForms`) that redirect back with "Added."/"Removed.", so no live connection. Nothing listed yet: "Add what
  you wear" comes first. Streamed; states: loading (card shapes), didn't load (Try again), no profile (photo block and
  quiz button), nothing listed, plan, covered.
- **My sizes** (`/fit`): usual sizes as figures, the fits recorded as hairline rows with "Record a fit" under them,
  then "Which size should I buy?".
- **Admin** (`/admin`, `/catalogue`, `/shops/{key}`): tables are fine here; same tokens.

## Extension popup

360 px wide. The verdict comes first: tag and headline ("Wait: it was $24.90 on Nov 20"), then the name and price,
the price bar, the sizes (sold-out ones struck through), and "Open in Wearworth". Saving is automatic; the app key
lives behind a "Settings" link, not in the popup. Same tokens and fonts as the site (system fallbacks if offline).

## Telegram pick

One message per pick, as a photo with a short caption and one button:

```
[photo]
Buy now · Sunspel Riviera polo shirt
$78, usually $135
Lowest price in 90 days.
Your size: M.
[ View at shop ]
```

A short first message says how many picks there are today ("Good morning Temo. 1 thing is worth buying today.").
At most 5 pick messages a day; the rest are named on the website. No picture: the same caption as a text message.
