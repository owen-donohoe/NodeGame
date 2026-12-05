---
system: tooling
summary: Test projects, determinism gate, compile and doc checks, CI and editor tools used to verify changes.
sources:
  - .github/workflows/
  - Assets/Scripts/Editor/TestBridge.cs
  - Assets/Scripts/Backend/Editor/
  - Assets/Tests/
  - Assets/UI/Editor/UIToolkitDraftSetup.cs
  - Assets/UI/Editor/UIToolkitHUDSetup.cs
  - Assets/UI/Editor/UIToolkitLobbySetup.cs
  - docs/attesters/
  - docs/computations/
  - dotnet/NodeWar.sln
  - dotnet/Directory.Build.props
  - scripts/
verified: d1d9d473
---

# Tooling

## Purpose
Separate evidence about rules, compilation and Unity wiring, so a passing check is not mistaken for broader coverage.

## Owns
- `scripts/`, `.github/workflows/`, `docs/attesters/`, `docs/computations/`, `docs/skills/`.
- `dotnet/` solution and shared props (each test project belongs with the module it guards).
- `Assets/Scripts/Editor/TestBridge.cs` (assembly `NodeWar.TestBridge`), UI Toolkit setup menus in `Assets/UI/Editor/`, and Unity test assemblies in `Assets/Tests/`. Listed in sources but behaviour-owned by `backend-client` and `cloud`: `Backend/Editor/` export tools.

## Inputs
- Sources linked or globbed into `dotnet/` projects from every pure module, including `simulation`, `match-log`, `netcode`, `bots` and terrain logic from `map-builder`: they compile without UnityEngine.
- Unity-facing sources from `match-flow`, `world-view`, `input`, `match-ui`, `lobby-ui` and `map-builder` for compile-check: the main checkout's `Library/` exists.
- Card frontmatter and git history from every module, for budget and freshness checks.

## Outputs
- `dotnet test dotnet/NodeWar.sln` to every module: Editor-free pass or fail.
- `scripts/compile-check.ps1` to Unity-facing modules: compiles asmdefs and asmref source roots with declared references, excluding stale project/predefined DLLs; blind to scene and prefab wiring.
- `scripts/sim-guard.ps1 [-Path]` to `simulation`, `economy`, `commands`, `board`, `draft`: exit 1 on mechanical determinism violations only.
- Determinism receipt and `docs/attesters/hash_baseline.ps1` verdict to `simulation`: both pinned cases ran and passed on a fresh receipt.
- `scripts/doc-budget.ps1 [-Only]`: card frontmatter, headings, word budgets, no history.
- `scripts/context.ps1 -Systems a,b [-Out] | -List`: full cards, neighbours' Purpose, Inputs and Outputs, and the determinism contract for simulation modules.
- `scripts/okf-stale.ps1 [-JsonPath]`: documents whose sources moved past their stamp.

## Files
- `scripts/run-tests.ps1`, `run-tests-live.ps1`, `Editor/TestBridge.cs`: Unity EditMode runs writing `TestResults/results.xml`.
- `scripts/hooks/pre-commit`: opt-in guard and budget blocks, advisory freshness.
- `scripts/okf-stale-hook.ps1`: session-start freshness report.
- `scripts/merge-doc-review.ps1`, `test-merge-doc-review.ps1`: post-merge review dashboard in `notes/Merge review.md` and its fixture test.
- `scripts/matchmaker-spike.ps1`: live ranked-queue probe against a UGS environment.
- `.github/workflows/determinism.yml`: guard, Release suite, receipt and attester on Windows and Linux.
- `.github/workflows/docs.yml`: doc budget and merge-review test. `merged-docs.yml`: dashboard commit and tracking issue after merges to main.

## Invariants
- Tests compile the shared sources, never copies.
- Keep the simulation library netstandard2.1, C# 9 and NUnit 3.x to match Unity.
- Never parallelise fixtures: simulation settings are process-global.
- Produce the receipt from `NodeWar.Simulation.Tests` alone; a solution-wide logger overwrites it.
- Never re-pin a baseline to make a diverging CI leg pass.
- Scene, prefab and meta changes go through a connected Editor, never hand-edited YAML.
- The merge workflow never edits prose or stamps.

## Status
- Done: dotnet suites, two-OS determinism gate, doc budget in CI, compile check, Unity runners, freshness dashboard.
- Done: pure module sources use folder globs; mixed Unity folders keep explicit helper links. Compile-check resolves asmrefs and checks declared assembly edges.
- Expected: wave 5 adds the Grid rig.

## Pressure points
- Regex guards cannot prove sort totality, tick order or hasher registration.
- Test files and helpers in mixed Unity folders still require explicit project links.
- Live Editor runs can test stale assemblies; the attester skips, rather than fails, freshness it cannot read.

## Tests
`scripts/test-merge-doc-review.ps1` covers the dashboard; other scripts are exercised by use. Procedures: [run-dotnet-tests](../skills/run-dotnet-tests.md), [run-editmode-tests](../skills/run-editmode-tests.md), [drive-the-editor](../skills/drive-the-editor.md). The `Sweep` category and the client/export release test run only on request. No check sees rendering, input delivery or scene wiring.
