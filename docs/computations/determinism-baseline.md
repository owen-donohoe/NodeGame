---
type: Attested Computation
title: Determinism baseline
description: Runs a known board for a known tick count and compares the state hash against a recorded baseline.
tags: [determinism, testing, attested, simulation]
runtime: [dotnet-test, unity-editmode]
parameters:
  - { name: fixture, type: string, required: true }
  - { name: ticks, type: integer, required: true }
executor:
  resource: docs/skills/run-dotnet-tests.md
  receipt: [commit, fixture, ticks, state_hash, tests_passed]
attester:
  resource: docs/attesters/hash_baseline.ps1
generated: { by: claude-opus-5, at: 2026-08-31T00:00:00Z }
verified:
  - { by: claude-sonnet-5-5, at: 2026-12-03T00:00:00Z }
verified_at_commit: 01aebc96
status: stable
sources:
  - id: tests
    resource: Assets/Tests/EditMode/Tests/DeterminismBaselineTests.cs
    title: DeterminismBaselineTests and the pinned constants
  - id: fixture
    resource: Assets/Tests/EditMode/Tests/TestBoardFactory.cs
    title: TestBoardFactory.BuildThreeNodeBoard
  - id: hasher
    resource: Assets/Scripts/Game/Simulation/SimulationStateHasher.cs
    title: SimulationStateHasher.ComputeHash
  - id: sim-loop
    resource: Assets/Scripts/Game/Simulation/GameSimulation.cs
    title: GameSimulation.SimulateTick
  - id: contract
    resource: docs/contracts/determinism.md
    title: Simulation Determinism Contract
  - id: build
    resource: dotnet/NodeWar.Simulation/NodeWar.Simulation.csproj
    title: The build definition the gate compiles through
  - id: gate
    resource: .github/workflows/determinism.yml
    title: The CI job
  - id: sim-version
    resource: Assets/Scripts/Game/Simulation/SimulationVersion.cs
    title: SimulationVersion.Current and bump policy
  - id: attester-script
    resource: docs/attesters/hash_baseline.ps1
    title: Required cases and receipt freshness checks
  - id: dotnet-runner
    resource: docs/skills/run-dotnet-tests.md
    title: Receipt commands
---

# Computation

Build a known board, advance it with a known command set, and fold
`SimulationState` into one integer with `SimulationStateHasher.ComputeHash`.

Both sanctioned fixtures use `TestBoardFactory.BuildThreeNodeBoard`: player 0's
Core (node 0) and player 1's Core (node 2) joined by a neutral connector, one
Idle villager each, link weights 1, `GameBalanceData.Default()`.

| Fixture | Ticks | Commands | Baseline hash |
|---|---|---|---|
| `EmptyTick` | 100 | none | `2084609368` |
| `MoveAndCombat` | 4 | both villagers `Move` to node 1 | `-1780012649` |

A different board or tick count is a different computation. A new fixture adds a
constant, a test and a row here in one commit; other `TestBoardFactory` boards are
not sanctioned.

The constants are in `DeterminismBaselineTests.cs` with
`BaselinesPinnedAtSimVersion = 6`. `SimVersion_MatchesPinnedBaselines` compares
that with `SimulationVersion.Current`; it cannot tell whether someone edited only
the hashes. These are state fingerprints; `BalanceHasher` covers balance data.
`BreachTempoTests` carries the same two constants.

## Where it runs

`dotnet test` ([run-dotnet-tests](../skills/run-dotnet-tests.md)) is the declared
executor; the Unity runners ([run-editmode-tests](../skills/run-editmode-tests.md))
run the same source. `.github/workflows/determinism.yml` runs it on Ubuntu and
Windows on every push and pull request and attests each leg, so two green legs
mean identical integers across operating systems.

**A hash that differs between legs is a finding about the simulation, not a CI
problem.**

## What the attester checks

`docs/attesters/hash_baseline.ps1` reads `TestResults/results.xml`:

1. Both fingerprint cases are present and passed.
2. The receipt is newer than the last commit touching
   `Assets/Scripts/Game/Simulation/`.
3. It is no older than the newest `.cs` file there or in
   `Assets/Tests/EditMode/Tests/`, so uncommitted edits count.

Exit 0 passes, 1 fails, 2 means no receipt. A failed run is unattested: do not
claim the simulation change is safe. It does not require
`SimVersion_MatchesPinnedBaselines` (the full suite does), and it skips, rather
than fails, a freshness check whose commit date or sources it cannot read.

## Re-pinning

1. Confirm the change is intended and know why the hash moved.
2. In the same commit as the cause, update the constants (both test files), the
   table, and `BaselinesPinnedAtSimVersion`, with `SimulationVersion.Current`
   when rules changed. A pure balance edit needs no version bump, because the
   handshake compares the balance hash.
3. Say why in the commit message.

Never update a baseline to make a red test green without knowing which change
moved it. See [the determinism contract](../contracts/determinism.md).
