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
  streamed (no live connection), so it shows at once and works without JavaScript. States:
  - **Loading:** date, "Today", "Reading today's prices…" and three quiet card shapes (no shimmer).
  - **Didn't load:** "Today's prices didn't load", our fault not yours, and a "Try again" button. Never a crash page.
  - **No profile yet:** a hero (headline, how it works in three numbered lines, "Take the style quiz", "Free, no
    account needed") beside one tall and two stacked outfit photos (above the text on phones), then the deals block
    and the status figures.
  - **Profile, nothing today:** "Nothing to buy yet" (before any verdict is possible, with the date the first picks can
    come) or "Nothing to buy today", then the deals block, the status figures, "While you wait" (wardrobe, quiz,
    deals), "Your next buys" and Telegram.
  - **Picks:** "Worth buying today" and how many; the strongest six as deal cards (at most two per brand, no name
    twice), "Show all N picks" (`?all=1`, up to 24, the rest on Deals), then "Your next buys", "Worth waiting for",
    Telegram, and why other good prices were held back.
  - **The deals block** (no picks): "Today's best deals" (up to 6 verified "buy now" on catalogue brands, photos first,
    at most two per brand). With none: "Marked down at the shops today", up to 6 items the shops marked down that are
    still too new to judge, one per brand, with a photo, tagged "Still learning", filtered by the person's style. They
    say "marked down from" the shop's price, never "usually" or "save": those words need our own history.
- **Deals** (`/deals`): every deal as cards, with tabs per verdict, opening on Buy now. One-line explanation of the
  verdicts under the tabs.
- **Item** (`/items/{id}`): picture, name, price, verdict and reason, then the price bar, the price chart and three
  facts (lowest, usual, days watched), "Delivered to Georgia" with the sum spelled out, a plain line that a brand's
  sale season needs a year of prices, and "View at shop".
- **Style quiz** (`/quiz`, `/quiz/new`, `/quiz/{id}`): six steps with a progress line. About you; outfits one at a
  time ("I'd wear it" / "Not me", 11 real photos per audience bundled in `wwwroot/looks`, Pexels); brands as real
  product photos from the database (tap: love, not me, clear) and colours; what to buy and never; usual sizes; a review
  that says "You lean X and Y" with the liked outfits, editable style words and the brands that fit.
- **My style** (`/style`): a mood board per person: liked outfits, style words, loved brands with a product photo,
  colours, wants, never, sizes, and "Retake the quiz". With nobody yet: a photo hero and one quiz button.
- **My wardrobe** (`/wardrobe`): "Buy next" (the plan in one sentence, then the top three steps, each with a told
  pick that fills it or "No deal at a real low for this yet"), "What you own" as slot cards with dots for owned of
  needed (a week of outfits, a rule of thumb), and "Add something you own" (kind chips, colour swatches, name, brand).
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
