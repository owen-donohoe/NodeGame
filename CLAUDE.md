# Node War: Claude instructions

Real-time strategy, 1v1 today (2v2 and free-for-all planned). Unity 6, namespace
`NodeWar`. Deterministic lockstep peer-to-peer matches; Unity Gaming Services
backend (Cloud Code referee and settlement, Cloud Save, Matchmaker). The board is
moving from one node per cell to a tile grid with multi-tile districts.

This file is read every turn and holds only what every turn needs.
`scripts/doc-budget.ps1` caps its size.

## Where truth lives

| What | Where |
|---|---|
| Behaviour | the code |
| Modules, their dependencies, the three flows | `docs/map.md` |
| One module: owned paths, inputs, outputs, files, status | `docs/systems/<module>.md` |
| What is being restructured, who owns what, frozen contracts | `docs/restructure.md` |
| How an engineer works, and the code standard | `docs/roles/engineer.md` |
| What the game is | `docs/game.md` |
| Future, now, done | Notion **Roadmap** (`/update`, `/orchestrate`) |
| Human learning notes | Obsidian vault `notes/` |

Docs describe what is true now and what is expected next. History is in git.

## Loading context

- **Planning or delegating:** use the `orchestrate` skill. Start from `docs/map.md`.
- **Working on a module:** `powershell -File scripts/context.ps1 -Systems <a>,<b>`
  prints those cards in full, plus each neighbour's Purpose, Inputs and Outputs.
  That is the whole context. Ask before reaching outside it.
- **Changing a card:** use the `system-docs` skill.

## Simulation boundary (non-negotiable)

Both peers run identical simulation from identical inputs; any violation desyncs.
Full contract: `docs/contracts/determinism.md`.

<!-- boundary:start -->
- No UnityEngine references anywhere in `Simulation/`
- Integer-only math — no float, double, decimal
- No `DateTime`, `Time.deltaTime`, or any frame/wall-clock API
- No `UnityEngine.Random`. Derive a seed from replicated state; a stored RNG lives
  on `SimulationState` and advances only inside `SimulateTick`
- Arrays or `List<T>` only — no Dictionary/HashSet iteration
- All sorts need total-order comparators with ID tiebreakers
- Tick order is canonical, never reordered: movement → combat → claiming →
  production → healing → respawns → win-check (sub-steps in the contract)
- View and UI never write `SimulationState`. All changes go through:
  `GameCommand` → `InputBuffer` → `CommandProcessor` → `SimulateTick`
- Every new `SimulationState` field must be added to `SimulationStateHasher`
- New `GameCommand` types need a `CommandProcessor` case and `InputSerializer`
  changes in the same commit
- Never hand-edit `.unity` scenes, prefabs or `.meta` files; change them through a
  connected editor, and only with instruction
<!-- boundary:end -->

## How to work

- Read the card before the code. Use plan mode for anything touching
  `Simulation/`, and name the tests to run afterwards.
- Follow the code standard in `docs/roles/engineer.md`:
  - fail hard on broken contracts;
  - validate only at untrusted edges;
  - comments only for a non-obvious why;
  - deliberate data structures;
  - reuse before writing.
- Prefer the smallest change that meets the goal. When intent is unclear, ask
  once, then proceed.
- Spawn sub-agents only through the `orchestrate` skill, or when the user asks.
- Keep `[SerializeField]` fields in the same file as their MonoBehaviour.

## Checking your work

- `dotnet test dotnet/NodeWar.sln` runs the headless suites. Details:
  `docs/skills/run-dotnet-tests.md`.
- `scripts/compile-check.ps1` type-checks Unity code against the real Unity
  assemblies. It cannot see scene or prefab wiring.
- If `unity status` reports a ready Editor, `docs/skills/drive-the-editor.md`
  covers scene wiring. Having no Editor is normal.
- **A hash that differs between CI legs is a simulation finding. Never re-pin a
  baseline to make CI green.**
- `scripts/sim-guard.ps1` is only the mechanical part of the `determinism-guard`
  skill.

## Keeping docs true

- When your commit moves a card's sources into REVIEW (`scripts/okf-stale.ps1`):
  1. Re-read the card against the diff and fix what drifted.
  2. Stamp `verified: <sha>` in a follow-up `docs: reverify <card> against <sha>`
     commit.
- Update a card's **Status** when you finish what it says is expected.
- `scripts/doc-budget.ps1` fails CI on word budgets, the card template, and dates,
  PR numbers or line numbers in cards. Cut detail rather than raise a budget.
- The merged-PR workflow queues vault and card drift in `notes/Merge review.md`.
  Never auto-stamp vault notes, and keep everything below **My understanding**.

## Commits

Use conventional prefixes (`feat:`, `fix:`, `docs:`, `refactor:`, `chore:`).
Roadmap items move to Done when their pull request merges.

## Response style

No trailing additions ("one more thing", "also worth noting"). Say each important
thing once, in the right place.
