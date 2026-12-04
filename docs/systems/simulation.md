---
system: simulation
summary: Deterministic match state, tick loop, movement, combat, territory, victory and state hash shared by live play and replay.
sources:
  - Assets/Scripts/Game/Simulation/SimulationState.cs
  - Assets/Scripts/Game/Simulation/GameSimulation.cs
  - Assets/Scripts/Game/Simulation/Pathfinding.cs
  - Assets/Scripts/Game/Simulation/TickEvents.cs
  - Assets/Scripts/Game/Simulation/SimulationStateHasher.cs
  - Assets/Scripts/Game/Simulation/SimulationVersion.cs
  - Assets/Scripts/Game/Simulation/NodeWar.Simulation.asmdef
verified: 401b706d
---

# Simulation

## Purpose
Produce identical results from identical tick-0 state and ordered commands, for live peers, local play, bots and the referee. If it diverges, matches desync and replays fail.

## Owns
- The files below, in `Assets/Scripts/Game/Simulation/`; assembly `NodeWar.Simulation` (pure, references nothing).

## Inputs
- `SimulationState` from `board`: built by `MatchFactory`; node and villager arrays are ID-indexed, and `MatchFactory.Configure` has installed balance and path multipliers.
- `GameBalanceData` from `economy`: installed through `GameSimulation.SetBalance` before the first tick, validated, read-only during play.
- Command mutations from `commands`: `CommandProcessor` applies each tick's ordered batch before `SimulateTick`.
- Tick calls from `match-flow` and `netcode`: one `SimulateTick(state, log)` per simulation tick (normally 10 per second), after the batch.

## Outputs
- `SimulationState` to `match-flow`, `netcode`, `world-view`, `match-ui`, `input`, `bots`, `match-log`: readers never write it. Node IDs are stable, consumed units stay in the villager array, and the array grows when units spawn and shrinks only on rollback.
- `TickEventLog` of flat `TickEvent {type, nodeID, villagerID, playerID, value}` (unused IDs -1) to `world-view`, `match-ui`, `bots`: moments only, append-only, outside state and hash. The driver owns and clears it; subscribers copy what they keep.
- `SimulationStateHasher.ComputeHash(state)` to `netcode`, `match-log`, `match-flow`: equal state gives an equal integer on every platform.
- `state.CopyFrom(source)` to `netcode`: restores into the same instance, deep-copying mutable arrays and sharing immutable node links.
- `Pathfinding.FindPath(state, askingOwnerId, startNode, endNode, moveSpeedTicks)` to `commands`, `world-view`, `bots`: a node-ID path; fewer than two entries means no route.
- `GetMoveLegDurationTicks` and `GetLinkWeight` to `world-view` and `bots`; `CountInfirmaryWorkers` to `match-ui`.
- `SimulationVersion.Current` to `netcode`, `match-log`, `cloud`: changes whenever the same inputs give different results.

## Files
- `SimulationState.cs`: enums, `NodeData`, `VillagerData`, `PlayerData`, `SimulationState` and `CopyFrom`.
- `GameSimulation.cs`: the tick passes; static balance.
- `Pathfinding.cs`: integer Dijkstra over physical leg ticks and ownership multipliers.
- `TickEvents.cs`: `TickEventType`, `TickEvent`, `TickEventLog`.
- `SimulationStateHasher.cs`: state fingerprint.
- `SimulationVersion.cs`: rules version.

## Invariants
- The [determinism contract](../contracts/determinism.md) holds: integers, no Unity or time APIs, arrays and lists, total-order sorts.
- Tick passes: movement, combat, claiming (breach before claim), production (workers, Storehouses, bank collection, auto-recruit), healing, respawns, win-check, then order resume and the `nextBreacherID` refresh.
- Neighbour ownership and Fortress resistance read tick-start snapshots.
- Every mutable field is hashed, copied by `CopyFrom` and initialised by `board` and runtime spawns.
- Event output never feeds a rule.
- A change to same-input behaviour bumps `SimulationVersion.Current` and is coordinated with the pinned baselines.

## Status
- Done: assembly exists; node-graph model with sticky orders, round-robin combat, signed claim bars, breach channel, tempo and sudden death.
- Expected: W1 delivered `NodeWar.Grid` beside this module; W3 adds its match model, units and commands; W6 deletes the node model.

## Pressure points
- Balance and path costs are process statics: no concurrent differently configured matches.
- Rules assume two seats (signed claim bars, `1 - ownerID`).
- `GameSimulation` couples movement, ownership and economy through pass order.

## Tests
`dotnet test dotnet/NodeWar.sln`: simulation tests (determinism baselines, movement, combat, claiming, breach, tempo, tick order, state hash, `SimulationStateCopyTests`) plus lockstep and replay suites. They cannot see two-machine behaviour past scripted links, view interpolation or scene wiring.
