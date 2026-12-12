# UX review (2026-12-12)

A read-through of every screen: the Blazor pages, the browser extension popup and the Telegram pick message.
Worst first. Mockups of a new look (two directions, A and B) are on the design canvas:
https://claude.ai/artifact/KGarcoscpfB2vFBZgkdWvW. No UI code changes until Temo picks one.

## Confusing

1. **The app opens on the operator's screen.** `/` is "Data quality", a 13-column table about shops. A shopper's
   first question ("what should I buy today?") has no home page. The top bar mixes shopper pages (Style, Picks,
   Deals, Fit) with operator pages (Catalogue, Data quality, Jobs) in one row of seven links with no active state.
   *Fix:* a "Today" home with the day's picks; operator pages move under one "Admin" link.
2. **Deals is a spreadsheet.** Eight columns (Price, Shop says, Usual, Real discount, Days, Seen...), the verdict is
   column two, and the meaning of each verdict is a footnote at the bottom. All verdicts show at once, so the three
   "Buy now" rows sit among "Still learning", "Seen once" and "Fake sale". On a phone it scrolls sideways.
   *Fix:* open on "Buy now", one card per item: picture, price, "usually X", one plain reason, your size.
3. **The Telegram message is a wall of text.** Up to 8 picks in one message, each with "Price: / Style: / Size:"
   lines written for a developer. The header says "The price is the lowest of any size: check yours", which undercuts
   trust in the pick. Link previews are off, so there is no picture, and there are no buttons.
   *Fix:* a photo with a short caption (item, price, usual price, one reason, your size) and buttons: View at shop,
   Not for me, I bought it (the last two also feed the 8-of-10 check).
4. **The extension doesn't give a verdict.** It says "Lowest price so far" or "Lowest seen: $X", not "Buy now" or
   "Wait", so the most useful moment (on the product page) has the weakest answer. A password "App key" field sits
   in the popup every time; "Save this page again" is the main button though saving is automatic; offline it tells
   the user to run a `dotnet` command.
5. **Developer words everywhere.** Empty states give CLI commands (`collect`, `newsletters`); Picks shows
   "set `Picks:Telegram:BotName` (see README)"; sources read "collector", "Awin feed"; "score 7/10" with no scale
   explained; Catalogue uses route codes ("1 Feed", "2 Page data").
6. **"For: [Temo]" on every page.** With no sign-in, each page has a person dropdown and keeps the choice in the
   address. Easy to look at someone else's deals without noticing.
7. **Long page intros explain the machinery** (sources, days of history, Awin) instead of the result. Headings are
   questions ("Which brands are worth buying, and how do we see their prices?").

## Ugly

8. **No pictures anywhere.** Clothes are visual; every screen is text and tables.
9. **One pill for everything.** Grades, verdicts, routes, fit and confidence all use the same small rounded label,
   and meaning rests on red vs green alone.
10. **No type scale or rhythm.** One 24px heading, 15px everything else, cards and tables at the same weight.
    The extension uses a different (GitHub-grey) style from the web app.
11. **Default Blazor error bar** (yellow "An unhandled error has occurred").

## Slow (guesses from the code, not measured)

12. Deals and Data quality build the whole report on each load and show only "Loading…"; no skeleton or paging.
13. The style quiz lists all 41 brands as cards with two buttons each: a long scroll with no progress indicator, and
    changing brands silently resets the style words in step 3.
14. Fit puts two forms above the ledger before you see what you have recorded.

## Directions on the canvas

- **A · Calm stylist:** warm ivory, serif headings, black buttons; Deals as large picture cards with one reason
  each, "Worth waiting for" as a short list underneath; Telegram as one photo card per pick with buttons; extension
  shows the verdict and a small 60-day line.
- **B · Sharp price tool:** white and blue, data first; Deals as compact rows with a low-to-usual price bar and a
  detail panel with the 90-day chart; Telegram as one daily digest with a chart image and numbered shop buttons;
  extension opens with a big verdict banner.

Both drop the operator pages from the shopper's menu and use the same four links: Today, Deals, My style, My sizes.
