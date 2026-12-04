---
type: Executor Skill
title: Run the tests without Unity
description: How to run the .NET solution, produce the determinism receipt, and the rules the runner depends on.
tags: [testing, executor, dotnet, ci, receipt]
generated: { by: claude-opus-5, at: 2026-08-31T00:00:00Z }
verified:
  - { by: claude-sonnet-5-5, at: 2026-12-03T00:00:00Z }
verified_at_commit: d92ea44d
status: draft
sources:
  - id: solution
    resource: dotnet/NodeWar.sln
    title: The .NET solution
  - id: sim-project
    resource: dotnet/NodeWar.Simulation/NodeWar.Simulation.csproj
    title: Simulation library, netstandard2.1
  - id: test-project
    resource: dotnet/NodeWar.Simulation.Tests/NodeWar.Simulation.Tests.csproj
    title: Test project, linked sources
  - id: shared-props
    resource: dotnet/Directory.Build.props
    title: Shared LangVersion and compile-item settings
  - id: workflow
    resource: .github/workflows/determinism.yml
    title: The determinism CI gate
---

# Run the tests without Unity

No Editor, licence or Windows needed. This is the runner CI uses; it always
compiles first.

## Pass or fail

```
dotnet test dotnet/NodeWar.sln
```

One project: `dotnet test dotnet/<Project>`. A report states the commit, the
total and anything not run. Neither the solution nor `scripts/compile-check.ps1`
verifies scene or prefab wiring.

Outside the default run, invoke deliberately:

- Network tuning sweeps: `dotnet test dotnet/NodeWar.Network.Tests --filter "Category=Sweep"`.
- The release-content gate, `NewExportMatchesClientBalanceAndCatalog` in
  `NodeWarCloud.Tests`, run with a freshly migrated client balance and export
  before shipping.

## The determinism receipt

Produce it from the simulation project alone:

```
dotnet test dotnet/NodeWar.Simulation.Tests/NodeWar.Simulation.Tests.csproj \
  --logger "nunit;LogFilePath=<repo-root>/TestResults/results.xml"
powershell -File docs/attesters/hash_baseline.ps1
```

- Never pass `--logger` to the solution: projects overwrite each other's file.
- `LogFilePath` must be absolute; a relative one lands under the project folder,
  where the attester does not look.
- Exit code 0 means every test passed, 1 a failed test or build. Whether the
  determinism gate holds is the attester's answer; see
  [determinism-baseline](../computations/determinism-baseline.md).

## Rules the runner depends on

- Test and simulation sources are linked from `Assets/`, so Unity and .NET build
  the same text. The simulation test project globs
  `Assets/Tests/EditMode/Tests/**`; it also holds a dotnet-only balance-asset text
  guard, so totals differ from a Unity run.
- The Lobby, View, Network and MatchLog test projects list files one by one: add
  new files to the csproj.
- The simulation library targets `netstandard2.1` and `LangVersion` 9.0, matching
  Unity. NUnit stays on 3.x for the classic assertions Unity ships.
- Never add `[Parallelizable]` or `LevelOfParallelism`: `GameSimulation`,
  `CommandProcessor` and `Pathfinding` settings are process-global.

## In CI

`.github/workflows/determinism.yml` runs `sim-guard.ps1`, the Release solution,
the receipt and the attester on Ubuntu and Windows. **A hash that differs between
legs is a simulation finding. Never re-pin a baseline to make CI green.**

The Unity runners ([run-editmode-tests](run-editmode-tests.md)) answer a different
question: whether the code works in the Editor.
