# Weekly direction reviews

Written every Sunday by a scheduled review. Newest first. Each entry compares progress with the
current stage's check in [MISSION.md](MISSION.md#roadmap), lists the signals, and ends with one
sentence: are we still heading towards the mission? Keep the last 8 entries; older ones are
deleted (git history keeps them).

<!-- entries below -->

## 2026-12-27 - Stage 1 Foundation (last week of December; feature freeze since Dec 16)

**Stage check** (Stage 1 checks still predate the Dec 11 plan and the Dec 16 rebuild; third week flagged, still nobody owns the fix):
- Channel posts 3+ real deals a week: not yet. No channel or bot; the pick channel was parked by Temo on Dec 25 ("make what we have work first"). Will miss December.
- Shared inbox brings sale prices daily: not yet. Waits for a server; none chosen. Sale emails: 0 shops (docs/stores-read.md). Will miss December.
- Applications sent to every listed network: at risk. NETWORKS.md unchanged since Dec 12: FlexOffers, Sovrn, Admitad "Not applied"; Rakuten reapply date Dec 31 needs a live domain.

**Signals**
- Coverage: 16 of 50 shops with a working source (docs/stores-read.md, Dec 26), flat. Networks accepted: 1 (Awin); 10 Awin programmes, no outcome recorded.
- Value: **first real verdicts on Dec 25**: 135 Buy now, 53 Wait, 1,426 still learning (15 days of own history, 6,251 products). Picks sent 0 (no bot). Buy-now hit rate and money saved: not measured until picks are sent and checked 30 days later (`picks outcomes`).
- Reach: channel followers not measured (no channel); outside users 0.
- Health: scheduled runs 48 since Dec 20 (Collect 25, Read stores 23), 0 failed. CI on main red 3 times on Dec 25 after merging PRs with Temo's local commits, green again within 10 minutes and since. C#/Razor incl. tests 25.4k -> 27.2k lines (+7%). Temo's hours not measured.

**Moved:** all four Discovery docs approved Dec 23-25 (market, product + backlog, UX research, design system); PR #13 merged; rules now say straight to main (00bb15e); four data bugs fixed Dec 25 (fake "was" price, wrong size, wardrobe crash, shared-deals crash).
**Stalled:** DESIGN.md not yet rewritten from the design system; app audit not finished; no delivery spec (002+) written, so the freeze has no exit yet. Next up 1 (daily pipeline) still unticked.

**Drift:** 13 commits from Temo's PC on Dec 23 (~1,800 lines: deals by size, ranking by wardrobe gaps, stock rule, item kinds) are feature work with no spec, during the freeze, and broke the build on merge. Useful, but it skips the workflow Temo set on Dec 16. MISSION.md "Next up" and Stage 1 checks still describe the pre-rebuild plan; the backlog in 02-product.md is now the real order.

**Temo's next actions:** 1) Pull main and test Deals/Today against the first 135 Buy now verdicts; say what's wrong. 2) Decide whether your own local feature commits count as fixes or wait for a spec, so the freeze means one thing. 3) Pick and pay for the always-on server (spec 1 in the backlog needs it).
**Next worker thread:** rewrite DESIGN.md from 04-design-system.md, then finish the app audit and write spec 002 (always-on server + backups); fold a MISSION.md refresh (Next up, Stage 1 check) into it.

**Verdict:** On course for the rebuild, drifting on the roadmap: Discovery is done and real verdicts exist for the first time, but Stage 1 will close with none of its checks met and work is bypassing the spec gate.

## 2026-12-20 - Stage 1 Foundation (week 3 of December; feature freeze since Dec 16)

**Stage check** (Stage 1 checks still don't match the Dec 11 plan or the Dec 16 rebuild; nobody has aligned them yet):
- Channel posts 3+ real deals a week: not yet. No channel or bot. Dec 16 decision put personal picks for Temo + friends before any public channel, so this check is now out of date.
- Shared inbox brings sale prices daily: not yet. Decided Dec 16 to bring it back via one app Gmail once a server exists; no server chosen yet.
- Applications sent to every listed network: at risk. NETWORKS.md tracker unchanged since Nov 25 (FlexOffers, Sovrn, Admitad "Not applied"); Rakuten's reapply date Dec 31 needs a live domain.

**Signals**
- Coverage: 16 of 50 shops with a working source (docs/stores-read.md, last changed Dec 13; 17 last week, one lost). Sale emails 0 shops from the runner. Networks accepted: 1 (Awin); the 10 pending Awin programmes have no recorded outcome.
- Value: picks sent 0 (no bot). Buy-now hit rate, money saved: not measured; own history Dec 11-20, so the first real "buy now" (14 days) is ~Dec 26.
- Reach: channel followers not measured (no channel); outside users 0.
- Health: **scheduled runs fixed**: 28 scheduled runs since Dec 14, 0 failures; Collect ran and saved the price DB daily (release asset updated today 06:01 UTC, 4.1 MB). CI green. C#/Razor incl. tests 20.5k -> 25.4k lines (+24%, all on Dec 13). Temo's hours not measured.

**Moved:** Dec 13: four pages polished and approved, stylist layer, Reddit tips (off), release check with 10 fixes; Dec 16: schedule fix (frequent cron + age gate) that made daily collection real. PR #13 (spec workflow + audit) approved Dec 16.
**Stalled:** since Dec 16 nothing reached main: PR #13 is approved but unmerged for 4 days, so Discovery (market research) has not started. No server picked. Next up 1 (daily pipeline) still unticked: post text not built.

**Drift:** Dec 13 added ~5k lines of UI and a Reddit source that is switched off, against "keep the codebase small"; the freeze was the right correction. MISSION.md still says "commit straight to main" and its Roadmap checks predate both the Dec 11 plan and the Dec 16 decisions. Unowned: updating MISSION.md (rules, Stage 1 check, Next up) to the rebuild plan.

**Temo's next actions:** 1) Merge PR #13 (it unblocks everything else). 2) Apply to FlexOffers, Sovrn Commerce and Admitad, or strike them from NETWORKS.md. 3) When the server option comes, sign up (~$5-25/mo).
**Next worker thread:** Discovery 01-market (market research), then a MISSION.md update so the Roadmap and Next up match the rebuild.

**Verdict:** Stalled on a decision, not on code: the data pipeline is finally collecting daily, but the rebuild has waited 4 days on one merge and the Stage 1 checks no longer describe the plan.

## 2026-12-13 - Stage 1 Foundation (week 2 of December; plan reordered by Temo on Dec 11)

**Stage check** (the Roadmap's Stage 1 checks no longer match Next up: Temo moved the shared inbox to Later and the domain to last):
- Channel posts 3+ real deals a week: not yet. No channel; Telegram is Next up 2, waiting for deals.
- Shared inbox brings sale prices daily: not yet, and now parked under Later. The check should change or go.
- Applications sent to every listed network: at risk. NETWORKS.md tracker untouched since Nov 25: FlexOffers, Sovrn, Admitad still "Not applied".

**Signals**
- Coverage: 17 of 50 shops have a working price source (9 Shopify .json, 7 page JSON-LD, Uniqlo API), up from ~3 on Nov 25; source docs/stores-read.md. Sale emails: 0 shops read in 60 days from the runner (personal inbox only). Networks accepted: 1 (Awin).
- Value: picks sent 0 (no bot token). Buy-now hit rate and money saved not measured: price history is Dec 11-12 only, so no real "buy now" exists yet.
- Reach: channel followers not measured (no channel); outside users 0.
- Health: CI green (run 77, 4cee536). Collect prices: 4 of 4 runs failed (data saved, but the store check failed: Red Wing 62 vs 190 products). **Scheduled runs: 0 ever** in the repo; every collect/read run was started by hand, none since Dec 12 10:00 UTC, so the "daily" history is not growing. C#/Razor 16.7k -> 20.5k lines (+23%). Temo's hours not measured.

**Moved:** 58 commits Dec 11-12: store reader (ticked), daily store check, collect-prices workflow with a lasting price DB, "verified twice" rule, real store samples as tests, robots.txt, retries, redesign on Atelier Kō, Today page.
**Stalled:** the daily pipeline (Next up 1) is not ticked: no scheduled run, no post text. All of Temo's Stage 1 steps (channel, bot, three applications).

**Drift:** the redesign and Today page (UI) came before the pipeline produces a single real deal; they show "No deal passed our checks" for at least two more weeks. +3.8k lines in a week again pulls against "keep the codebase small". Nobody owns: fixing the Roadmap's Stage 1 check to match the Dec 11 plan.

**Temo's next actions:** 1) Open the Actions tab and confirm Collect prices and Read stores start on schedule (GitHub may hold new cron schedules; a manual run or a push to the workflow file usually wakes them). 2) Create the bot and public channel with @BotFather (5 minutes; Next up 2 needs them). 3) Apply to FlexOffers, Sovrn Commerce, Admitad, or strike them from the plan.
**Next worker thread:** Next up 1, daily pipeline: make the scheduled run actually fire and pass (Red Wing threshold), then the small-model post text; also align the Stage 1 check with the Dec 11 plan.

**Verdict:** Drifting slightly: the store reader was a real coverage jump, but the price history that every deal depends on is not being collected daily, and UI work got ahead of it.

## 2026-12-06 - Stage 1 Foundation (week 1 of December)

**Stage check:**
- Channel posts 3+ real deals a week: at risk. No channel link anywhere in the repo or site; deal-posting code still not built and not in Next up.
- Shared inbox brings sale prices daily: not yet. Next up 1 still open; no app Gmail recorded anywhere.
- Applications sent to every listed network: at risk. NETWORKS.md tracker unchanged: FlexOffers, Sovrn, Admitad "Not applied"; CJ payment step was due 2026-12-01.
- Domain: not yet. Site repo has no CNAME, no commit since 2026-11-23; wearworth.app purchase not confirmed (RDAP lookup blocked from the review's network).

**Signals**
- Coverage: unchanged, 41 brands / 51 shops; live per-brand counts not measured (`catalogue` CLI on Temo's PC). Networks accepted: 1 (Awin), 10 programmes pending, none recorded as decided.
- Value: picks sent 0 (no bot token); hit rate, money saved, items worn not measured (`picks outcomes`).
- Reach: channel followers not measured (no channel); outside users 0.
- Health: CI green (run 37, 52ab0aa). C#/Razor incl. tests 16.7k lines, flat. Temo's hours not measured.

**Moved:** nothing. The only commit in 8 days is last week's review. No Next-up item ticked.
**Stalled:** everything; 11 days since the last product commit (2026-11-25), and none of Temo's Stage 1 steps (domain, Gmail, channel, three applications) shows up.

**Drift:** none in code (nothing was built). Still unowned: posting deals to the channel (a Stage 1 code item missing from Next up) and recording Temo's hours. Picks code keeps waiting for a bot token and for inputs.

**Temo's next actions:** 1) Buy wearworth.app and create the app Gmail tonight (10 minutes; unblocks domain, shared inbox, Rakuten/Partnerize). 2) Apply to FlexOffers, Sovrn Commerce, Admitad (no traffic needed). 3) Create the bot + public channel in @BotFather / Telegram.
**Next worker thread:** Next up 1, shared brand inbox, can start now with a placeholder address; also add "post real deals to the channel" to Next up.

**Verdict:** Stalled: two weeks with no movement on Stage 1, and with three weeks of December left the channel and network checks are now at risk.

## 2026-11-29 - Stage 1 Foundation (starts December)

**Stage check** (Stage 1 is due in December, so "not yet" is expected; this is the baseline):
- Channel posts 3+ real deals a week: not yet. No channel exists in the repo or the site; posting code is not built.
- Shared inbox brings sale prices daily: not yet. Next up 1 is unstarted; waits for Temo to create the app Gmail.
- Applications sent to every listed network: not yet. NETWORKS.md tracker: FlexOffers, Sovrn, Admitad "Not applied"; CJ payment pending.
- Domain: not yet. Site repo has no CNAME; last site commit 2026-11-23. wearworth.app not confirmed bought.

**Signals**
- Coverage: 41 catalogue brands / 51 shops; per MISSION.md ~1 brand on a daily feed (Uniqlo), 2 on Chrome watch, ~29 sale emails, ~9 with nothing. Live per-brand counts not measured (needs `catalogue` CLI on Temo's PC). Networks accepted: 1 (Awin); 10 Awin programmes pending.
- Value: picks sent 0 (no Telegram bot token yet); buy-now hit rate, money saved, items worn: not measured (`picks outcomes` once picks run).
- Reach: channel followers not measured (no channel); outside users 0.
- Health: CI green on main (run 36, 7c8cdda). C#/Razor lines 13.6k -> 16.7k this week (+23%). Temo's hours not measured (nothing records them).

**Moved:** 10 commits on 2026-11-25: codebase health pass (one PriceWriter), quality catalogue, style quiz, smart picks + Telegram, networks research, roadmap. Four Next-up items ticked in one day.
**Stalled:** nothing at all since 2026-11-25 (4 days): no commits, and none of Temo's Stage 1 steps show up anywhere.

**Drift:** picks + Telegram are Stage 2 code built before Stage 1's sources exist, so they have no data to send yet. Not wasted, but the code is now ahead of the inputs. The +3k lines in a week pulls against "keep the codebase small". Nobody is doing: Telegram deals-channel posting (a Stage 1 code item missing from Next up); a way to record Temo's weekly hours.

**Temo's next actions:** 1) Buy wearworth.app and create the app Gmail (unblocks the domain, shared inbox and Rakuten/Partnerize). 2) Apply to FlexOffers, Sovrn Commerce and Admitad (no traffic needed). 3) Create the bot and the public channel via @BotFather / Telegram.
**Next worker thread:** Next up 1, shared brand inbox (once the Gmail exists); add "post real deals to the channel" to Next up.

**Verdict:** On course but now gated on Temo: the code ran ahead in one burst, and Stage 1 will stall unless the domain, Gmail, channel and three applications happen in the first week of December.
