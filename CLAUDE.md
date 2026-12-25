# Rules for every agent and every change

Read this whole file before you do anything in this repository. Then read the files your role names
(`.claude/agents/<role>.md`). If a request breaks a rule here, stop and say which rule.

The goal and roadmap are in [docs/MISSION.md](docs/MISSION.md), the code layout in
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), the look in [docs/DESIGN.md](docs/DESIGN.md), and the workflow in
[docs/specs/README.md](docs/specs/README.md).

## Current state: feature freeze

Since 2026-12-16 no new feature work starts. Only work that comes from an approved spec in `docs/specs/` is built.
First comes Discovery (`docs/discovery/`), then the app audit
[docs/specs/001-app-audit/spec.md](docs/specs/001-app-audit/spec.md) is finished on top of it. Bug fixes
that stop data from being lost or wrong may go ahead as a small commit with a test.

## How work flows

Two phases, one role agent per step. Work passes between agents only through files in the repo.

**Discovery** (once, then refreshed when the market or the product changes), in `docs/discovery/`. Each document
is approved by Temo before the next one starts, and no spec is written before all four are approved:

1. **PM research** (`01-market.md`): market, competitor teardowns, target user, what they pay for, success metrics.
2. **Product** (`02-product.md`): vision, positioning, the one core user journey, prioritised backlog.
3. **UX research** (`03-ux-research.md`): personas, jobs to be done, heuristic review of the app, reference apps,
   UX principles.
4. **Design system** (`04-design-system.md`, then DESIGN.md is rewritten from it): type, colour, spacing, components.

Discovery is sourced research, not opinion: every claim about a market, a competitor or users has a link or names
where it was observed (an app screen, a review, a report), with the date. Guesses are labelled as guesses.

**Delivery**, per backlog item, in `docs/specs/NNN-name/`: **spec, plan, tasks, build, review, QA**. Temo
signs off twice:

1. **Spec**: the need, user stories and acceptance criteria (`spec.md`, Status: Approved). Every spec names the
   discovery findings and backlog item it comes from.
2. **Plan**: data model, components and risks (`plan.md`, Status: Approved).

- **Work is committed straight to `main`. No pull requests, no other branches** (Temo, 2026-12-25). Temo pulls
  `main` and tests locally.
- A commit goes to `main` only when the tests that touch it pass and `dotnet build` has no warnings. CI runs
  everything on each push to `main`; a red run is fixed before anything else is committed.
- One commit = one task from `tasks.md`. Small enough to review in 15 minutes (aim for under 400 changed lines,
  not counting fixtures and migrations).
- The agent that wrote a change never reviews it. The reviewer starts fresh, with no memory of the build, and
  reviews the commit on `main`; anything it finds is fixed in a new commit.
- Nothing is built from an unapproved spec or plan. If the plan turns out wrong while building, stop and send it
  back to the architect; don't improvise.

## Quality bar

Temo has under 3 hours a week, so every change must be worth keeping. The standard is "German engineering":
reliable, durable, trustworthy.

- **A wrong price is worse than no price.** Every source is checked before it is saved; no deal is shown or sent
  unless its price was read twice and the history behind it is the app's own.
- **Every store reader has a fixture test** with a saved real page, so a site change fails a test instead of
  silently returning nothing.
- **Every scheduled run reports what failed** and alerts Temo (a failed GitHub Actions run emails Temo).
- **Bounded everything**: retries with a limit, timeouts on every network call, rate limits per site.
- **Small, readable code. Nothing clever.** Prefer deleting code to adding it. Build only what an approved spec needs.
- **Every page has every state**: loading, didn't load, empty, normal; works on phone (390 px) and desktop
  (1440 px); passes axe (WCAG 2.1 AA); 44 px touch targets; follows DESIGN.md.

## Stack

- .NET 10 (C#, nullable on, warnings as errors via `Directory.Build.props`), one solution `SmartStylist.sln`.
- Modular monolith: `src/Modules/*` (one PostgreSQL schema each), hosts `SmartStylist.Web` (Blazor, static SSR
  with streaming) and `SmartStylist.Worker` (CLI + jobs).
- PostgreSQL 16 with EF Core migrations. Tests: xUnit; Postgres tests with Testcontainers.
- GitHub Actions for CI and scheduled runs. Secrets only in user-secrets or GitHub secrets, never in files.
- Package versions live in `Directory.Packages.props`. Adding a package needs a line in the plan saying why.

## Coding standards

- Module boundaries hold: Catalog and Wardrobe never reference each other; Picks may read both; hosts call module
  services, never their tables.
- One class does one thing. A file over ~300 lines or a method over ~40 lines needs a reason in the review.
- Pure logic (verdicts, parsing, matching) is in plain classes with no I/O, so it can be tested without a database.
- Names say what things are in plain English. Comments say why, not what.
- Log with `ILogger` and structured fields (`{Shop}`, `{Url}`), never `Console.WriteLine` outside the CLI's output.
- Dates are stored in UTC (`DateTimeOffset.ToUniversalTime()`), money as `decimal` with its currency.
- No dead code, no commented-out code, no "for later" options. Turned-off features are deleted or have a spec.
- Hard rules: never solve CAPTCHAs or fake a browser fingerprint, obey robots.txt and terms, never log in to shops
  for a user, never automate checkout, never advise splitting shipments to avoid customs.

## Tests

- Write the test first: it fails for the right reason, then the code makes it pass.
- Every acceptance criterion in the spec maps to at least one test or one QA screenshot, named in `tasks.md`.
- Database code is tested on Postgres (Testcontainers), not only SQLite: SQLite has hidden real bugs here before.
- Run the tests that touch your change while you work; CI runs everything on each push to `main`.

## Definition of done (for a task)

- [ ] It does one task from an approved `tasks.md`, and the commit message names the spec folder and task (e.g.
  `002-home T3: ...`).
- [ ] Every acceptance criterion it covers has a passing test or a QA screenshot.
- [ ] Tests passed before the commit; CI on `main` is green (build with no warnings, all tests).
- [ ] The reviewer's `review.md` entry says **Pass**, written by a session that did not build it.
- [ ] For anything a person sees: QA's `qa.md` entry says **Pass**, with phone and desktop screenshots of every state.
- [ ] Docs that the change makes wrong are fixed in the same commit (README, ARCHITECTURE, DESIGN, STORES).
- [ ] The task is ticked in `tasks.md`.
- [ ] The task is on `main`.

A spec is done when all its tasks are on `main` and QA has checked the whole flow on `main`. Then tick its line in
MISSION.md "Next up" and add what was learned, in three lines at most.

## Writing for Temo

Plain, short sentences. Lead with the result or the decision Temo has to make. No jargon Temo would have to look up,
no long lists of what you did. Screenshots instead of descriptions where possible.
