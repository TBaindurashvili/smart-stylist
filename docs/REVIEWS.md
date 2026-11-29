# Weekly direction reviews

Written every Sunday by a scheduled review. Newest first. Each entry compares progress with the
current stage's check in [MISSION.md](MISSION.md#roadmap), lists the signals, and ends with one
sentence: are we still heading towards the mission? Keep the last 8 entries; older ones are
deleted (git history keeps them).

<!-- entries below -->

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
