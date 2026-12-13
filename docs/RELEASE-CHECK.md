# Release check

Last full check: 2026-12-13 (main 5bf9950). Run the checklist below on your PC in Georgia before each public step.

## Result, 2026-12-13

| Area | Result | Notes |
| --- | --- | --- |
| Tests and CI | Pass | 435 tests, CI green on every commit. |
| Worker: read, collect, report | Pass | 16 stores, 40,000+ prices per run, all grades Clean. |
| Prices against live shop pages | Pass | 16 checked by hand (one per store): price, currency and size all matched. Stock matched where the shop shows it. |
| Bad pages, retries, robots.txt, alerts | Pass after fixes | A failed store fails the run, so GitHub emails you. Nothing crashes on a broken page. |
| Daily runs on schedule | Not yet | Dec 13: Collect prices fired once on schedule (85 min late) and skipped its 17:37 run; Read stores fired at 19:18 (15 h late) and failed on Shopify rate limits (429), now reported instead of failing. |
| Web: every page, 3 states, desktop and phone | Pass after fixes | No errors, no broken links, accessibility check (axe, WCAG AA) clean. |
| Real deals to post | Not yet | Only 3 days of prices. "Buy now" needs 14 days of the app's own prices, so about Dec 26 if both daily runs keep running. |

Fixed during the check: every Veja size read as in stock; a robots.txt blip shut a store out for the whole run; "-5" read as a price of 5;
every page crashed on a fresh database; picks showed women's dresses and a dog jumper to a men's profile; scarves and wellingtons got
"Your size: L"; the Today page drew 1,184 cards and Deals was 236,000 px tall; kids' shoes, candles and a night cream showed as deals
and quiz pictures; form fields, toggles and scrolling tables had no names for screen readers.

## Still blocks going public

1. **No real deals yet.** About Dec 26 at the earliest, and only if the daily runs keep going.
2. **The daily schedule is not proven.** If Read stores still has not run by itself on Dec 14, open Actions > Read stores and use
   "Disable workflow", then "Enable workflow" (or commit any small edit to `read-stores.yml` from your own account).
3. **The website must not be public as it is.** It has no sign-in: anyone could open Admin and see or change everyone's style
   profile and sizes. Fine on your PC; a Telegram channel needs none of it.
4. **Item gender is guessed** from the title and address. Women's items whose title does not say so (some Barbour) can still
   reach a men's pick.
5. **Telegram bot and channel** are not created yet (your step).

Gaps in test coverage: no tests for the web pages themselves (the browser check above was run by hand), none for the worker's
command line (`CliCommand.cs`), none for the Actions health-check scripts, and the collect → deals → picks path is tested
on SQLite only, not end to end on Postgres.

## Checklist on your PC (about 20 minutes)

1. `git pull`, then `dotnet test`. Everything passes (5 tests need Docker running).
2. `docker compose up -d`, then `dotnet run --project src/SmartStylist.Worker -- migrate`.
3. `dotnet run --project src/SmartStylist.Worker -- collect reebok uniqlo veja hilditchkey`. Every store says "Succeeded".
   Prices must be in USD (Hilditch & Key in GBP), never GEL. Any `PROBLEM` line is a fail.
4. `dotnet run --project src/SmartStylist.Worker -- report`. Those stores are graded Clean.
5. `dotnet run --project src/SmartStylist.Web` and open http://localhost:5227.
   - Today shows the welcome and the "Take the style quiz" button.
   - Take the quiz as yourself (men's clothes). Today then shows no women's or kids' items, and no candles or creams.
   - Deals: the tabs switch, "Show more" adds cards, and an item opens with its price history.
   - My sizes: add one fit, then ask "which size" for that brand.
6. Pick 3 deals, press "View at shop", and compare price and size on the shop's page.
7. In Chrome, press F12, switch on phone view (Ctrl+Shift+M) and repeat step 5 quickly: nothing is cut off, and the menu opens.
8. On GitHub, Actions: Collect prices has a green run with the "schedule" label twice a day, and Read stores once a day.
