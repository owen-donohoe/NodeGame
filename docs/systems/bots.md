---
system: bots
summary: The scripted local opponent and the headless balance rig that runs it against itself on shipped maps.
sources:
  - Assets/Scripts/Game/Input/BotPlayer.cs
  - Assets/Scripts/Game/Input/BotSuitChoice.cs
  - dotnet/NodeWar.BalanceRig/
  - dotnet/NodeWar.BalanceRig.Tests/
verified: e4776c89
---

# Bots

## Purpose
A local opponent that plays through the same command path as a person, and a rig that runs it for repeatable balance diagnostics. Rig numbers describe this policy, not optimal or enjoyable play.

## Owns
- `Game/Input/BotPlayer.cs` and `BotSuitChoice.cs` (Assembly-CSharp until integration; target `NodeWar.Bots`, pure).
- `dotnet/NodeWar.BalanceRig/` and `dotnet/NodeWar.BalanceRig.Tests/`.

## Inputs
- `SimulationState`, `Pathfinding` and `GameBalanceData` from `simulation` and `board`: state built by `MatchFactory`, balance matching what is simulated; the bot only reads.
- `InputBuffer` from `commands`: the sink for orders.
- `Evaluate()` calls from `match-flow`: once before each tick.
- Exported balance JSON (file name equals its hash) shipped with `cloud`, and catalog boards from `board`: the rig refuses boards without terrain.

## Outputs
- `GameCommand`s with `issuedOnTick = state.tickCount` to `commands`: they receive ordinary `CommandProcessor` validation; the bot never mutates state or ticks.
- `BotPlayer(state, buffer, playerID, defaultLinkWeight, balance)` to `match-flow`.
- `BotSuitChoice.Choose(state, balance, playerId, nodeId)` (used by the bot): an affordable, drafted, permitted combat suit, or None.
- Rig CSVs (matches, `.windows.csv`, `.flips.csv`) and a console summary to people tuning balance; see `dotnet/NodeWar.BalanceRig/README.md`.

## Files
- `BotPlayer.cs`: policy in priority order: Core emergency, Core intercept, paid respawn, node defence, expansion, military, economy.
- `BotSuitChoice.cs`: prefers Warrior, else the lowest enum value eligible.
- `NodeWar.BalanceRig/`: `RigSetupLoader` (balance, board, loadout), `MatchRunner` (prepare, seat swap, run), `TimelineMetrics`, `Report`, `Program` (CLI). Used by its tests.

## Invariants
- The rig and network tests link the bot sources, never copy them.
- Earlier priorities reserve villagers so later ones cannot issue competing orders.
- Apply commands P0 then P1, keeping each player's order. A capped match has no winner.
- Matches run sequentially: simulation configuration is process-global.
- Pre-match draft randomness stays out of tick time; paired seat-swap runs share one draft.
- Observers read only; timeline metrics add no simulation state.

## Status
- Done: the bot plays bot matches, including the unranked queue fallback; the rig runs paired seeds on shipped maps with timeline output.
- Expected: stream D holds this card but leaves the bot files in place; integration moves them to `Game/Bots/` with `NodeWar.Bots` and updates the linking csprojs; wave 5 adds a Grid bot and rig.

## Pressure points
- The bot issues only Move, Equip and Respawn: no Recruit, auto-recruit, Fortress upgrade, minion forging or remote Collect, so new-district rig runs prove repeatability only.
- Warrior preference and scripted heuristics can dominate balance conclusions.
- No in-process parallelism; this is not a learning environment.

## Tests
`NodeWar.BalanceRig.Tests` covers setup validation, repeatability, paired seats, suit choice and timeline metrics; `NodeWar.Network.Tests` also drives the bot. Neither shows live pacing, controls or presentation.
