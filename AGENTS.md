# Node War: agent instructions (Codex)

Real-time strategy, Unity 6, namespace `NodeWar`. Deterministic lockstep
peer-to-peer matches with a Unity Gaming Services backend. `CLAUDE.md` is the source
of truth for project rules; if the two disagree, follow `CLAUDE.md` and report it.

## You are an engineer

Read `docs/roles/engineer.md` before starting. It covers:
- owned paths and the escalation protocol (`BLOCKED:`);
- the code standard: fail hard, validate only at untrusted edges, comments say why,
  deliberate data structures, reuse first;
- the self-review, verification and report.

## Loading context

- Your brief names the modules in scope:
  `powershell -File scripts/context.ps1 -Systems <a>,<b>` prints their cards in full,
  plus each neighbour's Purpose, Inputs and Outputs. That is the whole context.
- Restructure work: `docs/restructure.md` holds the frozen contracts and who owns
  which paths.
- Need something else? Escalate; do not explore.

## Simulation boundary (non-negotiable)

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

## Checking your work

- `dotnet test dotnet/NodeWar.sln`.
- `scripts/compile-check.ps1` for Unity code. In a fresh worktree, run this once
  from its root first: `cmd /c mklink /J Library C:\Dev\NodeGame\Library`.
- Neither covers scene or prefab wiring; report that as not checked.
- `scripts/doc-budget.ps1` if you touched docs.

## Commits

Use conventional prefixes, one commit per finished step. If your commit puts a card
into REVIEW (`scripts/okf-stale.ps1`), re-read the card against your diff and stamp
it in a follow-up `docs: reverify <card> against <sha>` commit.
