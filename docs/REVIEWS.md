# Weekly direction reviews

Written every Sunday by a scheduled review. Newest first. Each entry compares progress with the
current stage's check in [MISSION.md](MISSION.md#roadmap), lists the signals, and ends with one
sentence: are we still heading towards the mission? Keep the last 8 entries; older ones are
deleted (git history keeps them).

<!-- entries below -->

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
