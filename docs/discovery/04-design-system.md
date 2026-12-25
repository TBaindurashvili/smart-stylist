# Design system

Status: Approved (Temo, 2026-12-25: "merge everything on main") · Builds on: [03-ux-research.md](03-ux-research.md) (approved 2026-12-23, Temo merged PR 17) ·
Written: 2026-12-23 · Agent: ui-designer

References: **P3** is UX principle 3 in 03, **problem 2** is problem 2 in 03's heuristic review, **[U11]** is a source
in 03, "backlog 7" is item 7 in [02-product.md](02-product.md). "Guess" marks a judgement with no source.

## Summary for Temo

1. **Keep the look, fix what breaks trust.** 03 found that the app already looks right on desktop, and you approved
   each page in mid-December. So the colours, the two fonts, square corners and hairlines stay. What changes is
   what the screens *say*: no struck-through shop "was" price, your size on every card, GEL at your door on every
   card, and no item without a photo.
2. **Six visible changes**: card text in one plain size (not the serif); a darker border colour for fields and chips
   so they pass accessibility; three menu links (Today, Watching, My style) in place of six plus a hamburger menu;
   no paper grain over photos; no slide-in animation that delays the answer; and the "status figures" panel deleted.
3. **Seven example screens** of the core journey, built only from these tokens and pieces, on phone and desktop:
   [components](screens/ds-00-components-desktop.png), [first visit](screens/ds-01-today-first-visit-phone.png),
   [quiz outfit](screens/ds-02-quiz-outfit-phone.png), [wardrobe gaps](screens/ds-03-quiz-gaps-phone.png),
   [Today with a pick](screens/ds-04-today-pick-desktop.png), [pick page](screens/ds-05-pick-page-phone.png),
   [nothing today](screens/ds-06-today-nothing-phone.png), [pick email](screens/ds-07-pick-email-phone.png). All 16
   pass axe (WCAG 2.1 AA) with 0 violations.
4. **Channel**: the web screens don't change with your email / Telegram / Messenger choice. Only the pick message
   does; the email version is drawn, and [Where the channel choice matters](#where-the-channel-choice-matters) says
   what changes for the other two.
5. **Next**: one docs commit rewrites DESIGN.md from this. App changes go through the specs, in
   the order under [Migration](#migration). No app code in this document.

## Direction

**A calm stylist who answers first.** It should feel like a quiet editorial fashion shop (SSENSE, Mytheresa, END.
[U11]) that talks like a straightforward friend (Monzo [U12]), with one thing those shops don't have: a plain
verdict you can trust.

| What it feels like | Why (03) | What it means on screen |
| --- | --- | --- |
| The answer is the biggest thing | P1 One answer first | Every page opens with a Display-size sentence: "One thing is worth buying today", "Nothing worth buying today". |
| Quiet | P2 Quiet unless it's worth it | Few colours, no badges beyond the verdict tag, no motion while waiting, at most one pick message a day. |
| Honest numbers | P3 Our numbers, never the shop's; Google price insights | Prices are compared only with our own usual price; the shop's "was" appears only in a red "the shop says…" note. |
| Personal | P4 Your size, or it isn't a pick | Every card for a person carries a size line. |
| Photo-led | P5 Pictures carry; SSENSE, END. | Every item on the same warm tile, photo matches the words, no letter placeholders. |
| Light to set up | P6 Minutes, not months; Cladwell gap list | Quiz steps are one question with big picture taps. |
| Cost in one sentence | P7; Mytheresa delivery sentence | "≈ 214 GEL at your door" under every price; the sum behind one closed row. |

What stays from today (03 "What already works"): warm ivory ground, Fraunces headings, Inter text, square corners,
hairlines instead of boxes, the ink button, 4:5 photo tiles, the picture-left product page with a sticky buy column,
the first-visit photo block, the one-photo outfit step and honest empty states.

Not in this system, because 03 gives no reason for it: dark mode, a phone app look, illustrations, icons beyond ✓,
+ and –.

## Tokens

The example CSS is [design-system/ds.css](design-system/ds.css). It is a reference for the later DESIGN.md and
app.css work, not app code.

### Colour

Contrast ratios are WCAG 2.1, computed from the hex values (script run 2026-12-23). AA needs 4.5:1 for text, 3:1
for large text and for borders a person needs to see (1.4.11).

| Token | Value | Use | Contrast (pair: ratio) |
| --- | --- | --- | --- |
| `--bg` | `#F7F4EE` | Page ground | ink on bg 15.77 |
| `--surface` | `#FFFFFF` | Fields, email body | ink on surface 17.31 |
| `--tile` | `#EFEBE3` | Behind every product photo | ink on tile 14.56 |
| `--ink` | `#191B1A` | Text, primary button, bg text on ink button | bg on ink 15.77 |
| `--muted` | `#5C605D` | Secondary text, labels | on bg 5.82, on tile 5.37, on quiet-soft 5.23, on accent-soft 5.34 |
| `--line` | `#E4DFD5` | Decorative hairlines between sections | 1.21 on bg: decoration only, never the only edge of a control |
| `--control` | `#857F73` | **New.** Borders of fields, chips and quiet buttons | on bg 3.62, surface 3.98, tile 3.34, quiet-soft 3.25 |
| `--accent` | `#176B4D` | Buy now tag, links, focus ring, selected outline | on bg 5.89, on tile 5.44; white on accent 6.47 |
| `--accent-dark` | `#12553D` | The green "why" line, "save $X" | on bg 8.00, on accent-soft 7.33 |
| `--accent-soft` | `#DCEFE6` | "Saved." notice | accent-dark on it 7.33 |
| `--warn` / `--warn-soft` | `#7A4E08` / `#F6E7CC` | Wait | warn on warn-soft 5.90, on bg 6.55 |
| `--bad` / `--bad-soft` | `#9C2F27` / `#F4D9D6` | Not a real sale, the shop's claim, errors | bad on bad-soft 5.52, on bg 6.71, on surface 7.37 |
| `--quiet-soft` | `#ECE8E0` | Checking again, Still learning, disabled button | muted on it 5.23, ink on it 14.17 |

Why `--control` is new: today's chips, quiet buttons and field underlines use `--line-strong` `#CFC8BB`, which is
1.51:1 on the ground and fails WCAG 1.4.11. People could still find them from the text inside, but a field with no
visible edge is easy to miss (H6 in 03). `#857F73` is the lightest warm grey that clears 3:1 on every ground we use.

Removed: `--line-strong` (replaced by `--control`), the letter-placeholder grey `#B9B2A5` (1.77:1, and P5 bans letter
tiles), and the fit/confidence greens `#EAF1DA` / `#3F5813` (the fit page folds into the pick, 02).

Rule: a colour never carries meaning alone. Every verdict, size problem or error also has words (WCAG 1.4.1; this
was already in DESIGN.md).

### Type

Two families, both free under the **SIL Open Font License 1.1**: **Fraunces** (Undercase Type,
[OFL.txt](https://github.com/undercasetype/Fraunces/blob/master/OFL.txt)) and **Inter** (Rasmus Andersson,
[LICENSE.txt](https://github.com/rsms/inter/blob/master/LICENSE.txt)), both read 2026-12-23. OFL lets us bundle
them with the app, so the app serves them itself (woff2, Latin) instead of calling Google Fonts: one fewer outside
call per page, and it works when Google is slow. Guess: the app stays in English for the friends stage; if Georgian
text comes, add **Noto Sans Georgian** (OFL) as the fallback, because neither font has Georgian letters.

| Role | Family, weight | Phone (< 1024 px) | Desktop | Use |
| --- | --- | --- | --- | --- |
| Display | Fraunces 500, −0.02em | 36/40 | 56/60 | The page's answer. One per page. |
| Heading | Fraunces 500, −0.01em | 24/30 | 28/34 | Section heads, the item name on the pick page. |
| Subheading | Fraunces 500 | 20/26 | 20/26 | Empty and error titles, the outfit's style word. |
| Lead | Inter 400 | 17/26 | 17/26 | The one line under an answer. Muted. |
| Body | Inter 400 / 500 | 15/24 | 15/24 | Card name (500), forms, everything read. |
| Small | Inter 400 / 500 | 13/20 | 13/20 | Why line, size line, GEL line, hints. |
| Label | Inter 500, capitals, 0.08em | 12/16 | 12/16 | Brand, date, step, menu links, button text. |
| Price | Inter 600, tabular figures | 15/22 on cards | 28/34 on the pick page | Every price. |

Changes and why:
- **Card names move from Fraunces 20 to Inter 15.** SSENSE uses one plain size for brand, name and price, and 03
  asks for "one type size for card text" (reference 1). A serif name on every card in a grid of 24 also made the
  Deals page busy (problem 8).
- **Fixed sizes instead of `clamp(40px, 6vw, 72px)`.** DESIGN.md said 40/44 and the CSS grew to 72 px; on the
  phone the item name took four lines (03 screen 11). Two fixed steps are easier to check.
- **Labels from 11 to 12 px.** 11 px capitals in muted grey are the hardest text to read on a phone; 12 px keeps
  the look. Guess: no source beyond common practice.
- **Three serif sizes, not six.** Fewer choices for every builder ("nothing clever", CLAUDE.md).

### Spacing

One scale, in px: **4, 8, 12, 16, 24, 32, 40, 48, 64, 96**. Every margin, padding and gap uses it (today's CSS also
uses 20, 56 and 104; those move to the nearest step). Gutters are 24 px on phones and 40 px from 1024 px; content
is at most 1280 px wide (DESIGN.md said both 1200 and 1280; 1280 is what the app uses). Space separates items; a
hairline separates sections (END. "space instead of lines", [U11]).

### Shape, elevation, focus

- **Corners: square** (`0`). Only colour swatches are round. DESIGN.md called the verdict tag "rounded" but the app
  has square tags since the Atelier Kō rebuild; square stays, since Temo approved those pages.
- **Shadows: none.** The only box-shadows are inset borders and the 3 px green outline on a selected picture.
- **Focus**: 2 px `--accent` outline, 3 px offset, on every control (5.89:1 on bg).
- **Touch**: every control is at least 44 px tall; primary buttons 48 px (CLAUDE.md quality bar).

### Motion

| Token | Value | Use |
| --- | --- | --- |
| `--fast` | 200 ms ease | Colour changes on hover and press. |
| `--slow` | 400 ms ease-out (0.16, 1, 0.3, 1) | The hairline above a card turning green, opening a row. |

Removed: the 950 ms "rise-in" on page heads and the item page, and the 520 ms outfit slide. They delay the answer by
up to a second (P1; 03 problem 14 is about speed already). The photo zoom on card hover may stay at 1.03 over
600 ms. With `prefers-reduced-motion: reduce`, nothing moves. Loading blocks never shimmer (already in app.css).

Removed: the paper-grain layer over the whole page. It sits on top of every product photo and tints it, against P5
("every photo on the same ground").

## Components

Each piece lists what it is made of, its states and its accessibility notes. The [component sheet](screens/ds-00-components-desktop.png)
([phone](screens/ds-00-components-phone.png)) shows them.

### Button
- **Anatomy**: label in Label type, 48 px tall, 32 px side padding, square.
- **Variants**: *primary* (ink, bg text; hover `--accent`); *quiet* (transparent, 1 px `--control` inset border;
  hover border `--ink`); *wide* (full width, on the pick page and in email). One primary per screen.
- **States**: default, hover, focus (ring), active (as hover), disabled (`--quiet-soft` ground, muted text, with a
  word: "Saving…"), loading (disabled plus the word). Today's green "wipe" on hover becomes a plain colour change:
  same feel, less code.
- **A11y**: a real `<button>` or `<a>`; the text says what happens ("View at the shop", not "Go").

### Text link
- Accent, underlined, 500 weight, at least 44 px tall to tap. Used for "Change", "Back", "All you're watching".
  Inline links in body text keep the plain underline.

### Chip (toggle)
- **Anatomy**: 44 px tall, 16 px padding, 13 px text, `--control` border. Pressed: ink ground, bg text and a ✓, so
  the state is never colour alone.
- **Rule from problem 6**: one meaning per chip. "Love" and "Not me" are two chips, not one chip that cycles through
  three states. Struck-through chips are gone.
- **States**: default, hover, focus, pressed, disabled. **A11y**: `aria-pressed`; groups have a visible label.

### Input and select
- **Anatomy**: label above, white field 48 px tall with a 1 px `--control` border, hint under it in Small muted.
- **Change**: today's fields are a bare underline (1.51:1). A full border on white passes 1.4.11 and reads as a field
  on a phone (03 problem 13 says the My sizes form "looks disabled").
- **Examples** are written as hints ("e.g. M"), never as grey placeholder text that looks like an answer
  (problem 9).
- **States**: default, focus (2 px accent), invalid (2 px `--bad` border plus a red line saying how to fix it),
  disabled. **A11y**: `<label for>`, `aria-describedby` for hint and problem.

### Verdict tag
- Label type in a small square block, top left of the photo or above the verdict line. Five values, words from
  DESIGN.md: **Buy now** (accent, white text), **Wait** (warn on warn-soft), **Checking again** and **Still
  learning** (muted on quiet-soft), **Not a real sale** (bad on bad-soft). Today's "Glance" cards drop the tag for
  items still being checked; that stays, the section heading says it.

### Price line (new rule)
- **Anatomy**: price (600) · "usually $165" (Small muted) · "save $67" (Small accent-dark).
- **Rule (P3, problem 2)**: "usually" is our own usual price from our own history; "save" only appears when that
  history supports it. **The shop's "was" price is never struck through.** If the shop claims a "was" our history
  doesn't back, the pick page shows the **shop's claim** note: a red-soft block, "The shop says £225. It has been
  £45 every day for 12 days." That note is also the reason behind "Not a real sale".

### Size line (new)
- Small text under the price: "Your size M: in stock" (ink) or "Not in your size" (bad colour, with the words). For
  a visitor with no profile it's left out. A card can't be a pick without the first (P4, backlog 7). When a fit is
  known: "(Sunspel M fit you well)" in muted.

### GEL line
- "≈ 214 GEL at your door", Small, ink, tabular. On the pick page it's the summary of a closed **disclosure row**
  that opens into the sum (item at the rate, shipping, forwarder fee, VAT or "none under 300 GEL"), Mytheresa's
  "detail one tap down" (P7, problem 11). No 40-word paragraph.

### Product card
- **Anatomy**: 4:5 tile with the verdict tag → brand (Label) → name (Body 500, two lines at most) → price line →
  why line (Small, accent-dark, only for a pick) → size line → GEL line. The whole card is one link; no buttons on
  grid cards (problem 8: two stacked buttons per card made a 6,906 px page). "Not for me" lives on the pick page
  and the large pick card.
- **Variants**: *grid* (2 columns on phones, 3 from 768 px, gap 40/16 then 56/32); *large pick* (photo 5/12 and
  text 7/12 on desktop, stacked on phones, with "See why" and "Not for me").
- **States**: hover (name underlined, photo zoom 1.03), focus (ring around the card), loading (skeleton below). An
  item without a photo is not a card state: it is never shown (P5, backlog 2), so the letter placeholder is deleted.

### Image (tile)
- Every product photo sits on `--tile` with `mix-blend-mode: multiply`, so a white shop background takes the same
  warm grey (END.'s one tile colour [U11]; 03 found our cards mix white, grey and ivory grounds). `object-fit:
  cover`, focus 20% from the top. Outfit photos (quiz, first visit) use the same tile.
- **A11y**: product photos get the item name as `alt` when they stand alone; inside a card that already names the
  item, `alt=""` so a screen reader doesn't read the name twice.

### Price history chart
- One dark step line of the daily lowest price, a dashed `--control` line at our usual price, a green dot on today;
  three labels under it (start date, "Dashed: usual price", Today). Plain server-drawn SVG with a text
  `aria-label` that says the answer ("usually $165, today $98, the lowest we have seen").
- **Rule (problem 11)**: drawn only when the price has moved. A flat line says nothing; then the facts rows say
  "£45 every day for 12 days".
- The **price bar** from DESIGN.md is dropped from the web pages: the usual line on the chart does its job, one
  drawing fewer. It may stay in the extension popup (not in the core journey, 02 "keep, don't extend").

### Facts rows and disclosure row
- Hairline rows, label left in muted, value right in tabular figures (from today). A disclosure row is a
  `<details>` with a 48 px summary and a + / – sign; no JavaScript.

### Outcome taps (new)
- Chips under "After you decide": **Bought it**, **Not for me**; later **Fits?** and **Worn 3+ times?** (backlog 9).
  Pressed shows ✓ and stays undoable. In email they are links that open the page already showing the result.

### Page header
- Label (date or step) → Display answer → at most one Lead line → hairline. Optional link on the right
  ("Change what you need"). Problem 1 and P1.

### Empty state
- Subheading or Display answer, one Lead line saying when it can change, and one next step. Example: "Nothing worth
  buying today. We'll email you when there is." No status figures, no method text (Temo's 2026-12-13 rule).

### Error state ("didn't load")
- Subheading "Today's prices didn't load", one muted line ("Nothing is lost. Try again in a minute."), quiet
  button "Try again". Never a developer error page (problem 4).

### Notice
- "Saved." / "Added." in accent-dark on accent-soft (7.33:1), one line, under the page header, with
  `role="status"`.

### Loading skeleton
- Quiet blocks in the shape of what's coming (tile plus two bars), `--tile` colour, no shimmer, `aria-hidden`, with
  a visually hidden "Loading…" for screen readers.

### Navigation
- **Desktop**: logo left, three links centred (**Today**, **Watching**, **My style**) in Label type, the person's
  name right (account and sign-out). Current page: ink text plus a 1 px green underline (not colour alone).
- **Phone**: logo and name on the first row, the same three links on a second row under a hairline. No hamburger
  menu: three links fit at 390 px, and visible links beat a hidden menu (H6 recognition over recall).
- **Why three**: 02 folds Deals into **Watching**, the quiz, My style, My wardrobe gaps and sizes into **My style**,
  and the fit page into the pick. Admin is only for Temo after sign-in, in the footer (problem 15).
- **Quiz steps** keep the header (so you can leave) and add a progress bar with "Step 2 of 5 · Outfits".

### Quiz pieces
- **Progress**: 4 px bar, ink fill, with the Label above it.
- **One photo, two answers**: photo up to 52% of the screen height, style word as Subheading, "Not me" (quiet) and
  "I'd wear it" (primary) side by side, Back and Skip the rest as text links. From today's approved step.
- **Gap slots** (new, P6, backlog 10): a grid of picture tiles, each the kind it names (a knit shows a knit, problem
  5); tap to pick, a 3 px green outline and "✓ Picked"; "Pick up to 3"; a count by Next.

## Page templates

**Breakpoints**: phone < 768 px, tablet 768-1023 px, desktop ≥ 1024 px. Checked at 390 and 1440 (CLAUDE.md).
**Grid**: one column on phones; on desktop a 12-column idea used as 7/5 (item), 6/5 (hero), 5/7 (large pick) and
3-up cards.

| Template | Used by | Shape |
| --- | --- | --- |
| **Answer page** | Today, Watching | Page header with the answer, then either one large pick card or a grid, then at most two sections ("Worth waiting for"). States: loading, didn't load, nothing today, picks. |
| **Pick page** | Item | Photo 7/12, sticky buy column 5/12 on desktop; stacked on phones in the order: photo, name, price, verdict, size, GEL, chart, View at the shop, outcome taps. |
| **Step flow** | Quiz, sign-in | One question per screen, max 640 px wide (880 for picture grids), progress on top, Back and Next at the bottom. |
| **Board** | My style | Page header ("Giorgi's style"), parts with their own heading and "Change", pictures first, empty parts as one line. As approved on 2026-12-13. |

Admin pages keep tables with the same tokens.

## Examples

Static HTML in [design-system/](design-system/) using only `ds.css`, screenshotted with Playwright at 390 × 844
and 1440 × 900 (full page, scale 1) on 2026-12-23. Names and prices are invented; photos are the Pexels outfit
photos already in the app (`wwwroot/looks`), so the knit card really shows a knit. axe-core 4 (WCAG 2.0 A, AA and
2.1 AA rules) found **0 violations** on all 16.

| # | Journey step (02) | Phone | Desktop |
| --- | --- | --- | --- |
| 0 | Component sheet | [phone](screens/ds-00-components-phone.png) | [desktop](screens/ds-00-components-desktop.png) |
| 1 | Link opens the site, first visit | [phone](screens/ds-01-today-first-visit-phone.png) | [desktop](screens/ds-01-today-first-visit-desktop.png) |
| 2 | Quiz: outfits | [phone](screens/ds-02-quiz-outfit-phone.png) | [desktop](screens/ds-02-quiz-outfit-desktop.png) |
| 3 | Say what the wardrobe needs | [phone](screens/ds-03-quiz-gaps-phone.png) | [desktop](screens/ds-03-quiz-gaps-desktop.png) |
| 4 | Morning: one pick | [phone](screens/ds-04-today-pick-phone.png) | [desktop](screens/ds-04-today-pick-desktop.png) |
| 5 | The pick page | [phone](screens/ds-05-pick-page-phone.png) | [desktop](screens/ds-05-pick-page-desktop.png) |
| 6 | Morning: nothing worth it | [phone](screens/ds-06-today-nothing-phone.png) | [desktop](screens/ds-06-today-nothing-desktop.png) |
| 7 | Pick email (if email is chosen) | [phone](screens/ds-07-pick-email-phone.png) | [desktop](screens/ds-07-pick-email-desktop.png) |

Not drawn: sign-in (backlog 5 has no spec yet), the monthly savings email (backlog 9), Watching as its own page
(it uses the Answer template and the grid card shown in 6).

## Where the channel choice matters

The web pages are the same whatever you pick. Only the pick message changes:

| | Email (drawn, screen 7) | Telegram | Messenger |
| --- | --- | --- | --- |
| Fonts and colour | System fonts (web fonts don't load in many mail apps), inline styles, white body on a light ground, 600 px wide | None: the app's look doesn't travel; photo + caption + buttons only | Meta's card template: photo, title, subtitle, up to 3 buttons |
| What carries over | Answer as the first line and in the subject; photo; price line; why line; size and GEL in one line; "See why"; outcome links | Same words as the email in the caption (DESIGN.md's Telegram pick, minus the shop's "was") | Same words, cut to Meta's title and subtitle lengths |
| Outcome taps | Links that open the pick page already showing "Bought it ✓" | Inline buttons, one tap | Buttons, but only inside Meta's 24-hour window (02 Channel) |
| P2 (quiet) | Subject line must read as a person's note, not a newsletter; "Stop these emails" link in the footer (03 [U10]) | Easier: no inbox competition | Breaks: a morning pick outside 24 h needs a paid message |
| Design work left | One email template piece; dark-mode mail apps invert colours, so text stays on a solid white block | Caption text only | A card plus the 24-hour rule in the pick logic |

If you choose Telegram, delete screen 7 from the plan and keep DESIGN.md's Telegram pick with the new price line. If
you choose Messenger, the morning moment needs a product decision first (02), not a design one.

## Migration

What changes from today's DESIGN.md and `app.css`, in order. Step 1 is docs only. The rest is app code, so each
lands inside the spec named for it (CLAUDE.md feature freeze); nothing here is a new feature.

| # | Change | Where it lands |
| --- | --- | --- |
| 1 | Rewrite DESIGN.md from this document (tokens, pieces, templates, words); drop the status panel, price bar on web, six-link nav and Telegram-first wording | One docs commit to `main` |
| 2 | Stop striking through the shop's "was"; price line against our own usual price; the shop's-claim note | Data pipeline spec (backlog 2-3). A wrong price on screen is also a "wrong data" bug fix CLAUDE.md allows now, as a small commit with a test, if Temo wants it sooner |
| 3 | Never show an item without a photo; delete the letter tile; one tile ground with multiply | Data pipeline spec (backlog 2) |
| 4 | Tokens in app.css: add `--control` and use it on fields, chips and quiet buttons; remove `--line-strong`, grain, rise-in, card-in and the green wipe; fixed type scale; labels 12 px; card names in Inter | First spec that touches the pages (Today/Watching), as one task |
| 5 | Three-link nav without the hamburger; Deals becomes Watching; My sizes folds away; Admin only for Temo | Cut spec (backlog 4) and sign-in spec (backlog 5) |
| 6 | Delete the status panel and figures; delete `.confidence-*` and `.fit-*` colours | Cut spec (backlog 4) |
| 7 | Pick email template (or Telegram caption) | Pick email spec (backlog 6) |
| 8 | Size line on every person's card | Size in stock spec (backlog 7) |
| 9 | Disclosure row for the GEL sum; chart only when the price moved | Size/GEL specs (backlog 7, 11) |
| 10 | Gap slots in the quiz; separate Love / Not me chips; hints instead of placeholders | Wardrobe gaps spec (backlog 10) |
| 11 | Serve Fraunces and Inter from the app (woff2, OFL notice in THIRD-PARTY-NOTICES.md) | Step 4's task |

The Atelier Kō MIT notice stays as long as its layout is used.

## What I could not check

- Real shop photos on the tile with multiply: this session can't load most shop images, so the examples use the
  outfit photos. Some shop photos have grey, not white, grounds; QA should check a few per shop when step 3 lands.
- How the email looks in Gmail's and Outlook's own apps (only rendered in Chromium here), including dark mode.
- Whether 12 px labels and the darker field borders still feel as calm as today to Temo: compare the component
  sheet with today's screens in 03.
