# How we build: discovery, then spec-driven delivery

The rules are in [CLAUDE.md](../../CLAUDE.md). This page is the map: who does what, which file they write, and where
Temo signs off. Each role is a Claude Code subagent in [`.claude/agents/`](../../.claude/agents/); start one with
"Use the `<role>` agent on `<folder>`".

## Phase 1: Discovery (`docs/discovery/`)

| Step | Agent | Reads | Writes | Temo |
| --- | --- | --- | --- | --- |
| 1 | `pm-research` | MISSION.md | `01-market.md` | approves |
| 2 | `product-owner` | 01 | `02-product.md` (vision, core journey, backlog) | approves |
| 3 | `ux-research` | 01, 02, the running app | `03-ux-research.md` | approves |
| 4 | `ui-designer` | 01-03, DESIGN.md | `04-design-system.md`, then a PR that rewrites DESIGN.md | approves |

A document starts as `Status: Draft`. Temo changes it to `Status: Approved` (or says so in the PR and the agent does).
The next step never starts on a draft.

## Phase 2: Delivery (`docs/specs/NNN-short-name/`)

One folder per backlog item from `02-product.md`, numbered in order.

| Step | Agent | Reads | Writes | Temo |
| --- | --- | --- | --- | --- |
| 1 | `spec-writer` | discovery docs, the backlog item | `spec.md` | **signs off** |
| 2 | `architect` | approved spec, ARCHITECTURE.md, code | `plan.md` | **signs off** |
| 3 | `task-planner` | approved plan | `tasks.md` | reads |
| 4 | `builder` | one open task | a branch + pull request (tests first) | |
| 5 | `reviewer` (fresh session) | the PR diff, spec, plan, task | entry in `review.md` + PR comment | |
| 6 | `qa-ux` | the PR's running app | entry in `qa.md` + screenshots | |
| 7 | | | | **merges** |

If the reviewer or QA says **Changes needed**, the builder fixes it on the same branch and the step runs again with a
new fresh reviewer. If a task shows the plan or spec is wrong, the builder stops and the work goes back a step.

## Files

- Templates: [`_templates/`](_templates/) here and [`../discovery/_templates/`](../discovery/_templates/).
- Screenshots go in `docs/specs/NNN-name/qa/` (PNG, deviceScaleFactor 1, so the repo stays small).
- Status line at the top of each file: `Draft`, `Approved (Temo, date)`, `Done`.

## Specs

| # | Spec | Status |
| --- | --- | --- |
| 001 | [App audit and rebuild direction](001-app-audit/spec.md) | Findings approved 2026-12-16; rebuild direction waits for Discovery |
