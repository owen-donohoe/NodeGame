---
name: system-docs
description: Keep Node War's module cards, map and router small and true. Use when a change alters a module's inputs, outputs, files, invariants or status; when okf-stale reports a card in REVIEW; when adding, splitting or retiring a module; or before writing anything into docs/.
---

# system-docs

The docs exist so that work loads one slice of context: a module's card in full,
its neighbours by inputs and outputs, and the map for orchestrators. They stay useful only if
they stay short and only if they say what is true now.

## What lives where

| File | Holds | Budget (words) |
|---|---|---|
| `CLAUDE.md` / `AGENTS.md` | What every agent needs every turn | 900 / 900 |
| `docs/README.md` | The router: one line per doc and card | 600 |
| `docs/map.md` | Every module, its assembly and allowed references; the flows; versions and boundaries; top pressure points | 1,500 |
| `docs/restructure.md` | Restructure in progress: frozen contracts, stream ownership, escalation | 2,200 |
| `docs/systems/<module>.md` | One module: purpose, owned paths, inputs, outputs, files, invariants, status, pressure points, tests | 700 |
| `docs/contracts/determinism.md` | The simulation contract | 2,600 |
| `docs/game.md` | What the game is, as a player meets it | 2,000 |
| Notion Roadmap | Future plans, current work, history | none |

`scripts/doc-budget.ps1` enforces the budgets, the card headings and the ban on
history, and fails CI.

## When a card must change

Change it in the same branch as the code when the change alters what a neighbour or
a planner relies on:

- an **Input** or **Output** (type, producer or consumer, precondition, guarantee);
- the **Files** list (a file another module touches is added, moved or removed);
- an **Invariant** or a **Pressure point**;
- the **Status** (expected work is now done, or new work is expected).

A new dependency between modules also updates **Allowed references** in `docs/map.md`.

An internal refactor that keeps all of those does not touch the card; okf-stale
may still flag it, and then re-reading and stamping is enough.

## Writing rules

- Present tense, what is true now. No dates, PR numbers, line numbers, "used to",
  "was renamed", or plans. Plans go to the Roadmap; history is git.
- Name types and files a reader must find; leave the rest to the code.
- **Inputs and Outputs first.** A neighbour reads only Purpose, Inputs and Outputs
  (`scripts/context.ps1` extracts exactly those), so they must be enough to use the
  module correctly. Each input states the precondition the module may assume; each
  output states what it guarantees.
- **Status** says what is done and what is expected next, naming the wave or
  stream, so an agent can route without asking.
- **Pressure points**: three lines at most, candid.
- Over budget? Cut what the code already says. If a card is still too big, the
  system is two systems: split it.

## Re-verifying a card (REVIEW from okf-stale)

1. `git diff <verified>..HEAD -- <the card's sources>`.
2. Re-read the card against that diff. Fix only what is now false; keep the
   template and the budget.
3. Set `verified: <sha of the code commit>` and commit
   `docs: reverify <card> against <sha>` on the same branch.

## Adding a system

1. Copy `docs/systems/_template.md` to `docs/systems/<name>.md` (lowercase, hyphens).
2. Fill it; `sources:` are repo-relative files or directories ending in `/`;
   `verified:` is the commit you checked against.
3. Add it to `docs/README.md` and to `docs/map.md` (module table and allowed references).
4. Name it as producer or consumer in each neighbour's Inputs or Outputs.
5. Add the name to the Roadmap's `Systems` options.
6. Remove what it takes over from any other card.

## Retiring or merging a system

Delete or merge the card, remove it from README and map, fix neighbours' Inputs and Outputs,
and run `scripts/doc-budget.ps1`.
