---
system: match-log
summary: Versioned log of confirmed commands and hashes: format, recorder, headless replay and the referee's consistency check.
sources:
  - Assets/Scripts/MatchLog/
  - Assets/Scripts/Backend/LocalMatchLogStore.cs
  - dotnet/NodeWar.MatchLog/
  - dotnet/NodeWar.MatchLog.Tests/
verified: 01aebc96
---

# Match log

## Purpose
One input log serves local replay data and server result verification. A referee rebuilds the match from it instead of trusting a claimed outcome.

## Owns
- `Assets/Scripts/MatchLog/` (assembly `NodeWar.MatchLog`, no engine references, references only `NodeWar.Simulation`), compiled again by `dotnet/NodeWar.MatchLog`.
- `dotnet/NodeWar.MatchLog.Tests/` and `Backend/LocalMatchLogStore.cs`.

## Inputs
- `MatchLogHeader`, `MatchSetup`, `BoardConfigData`, two `PlayerLoadout`s and `DraftPlacement[]` from `match-flow`: what tick zero was built from; ranked IDs in server record order.
- `RecordTick(tickBefore, applied)` and `RecordHash(tickAfter, hash)` from `match-flow` and `netcode`: confirmed ticks only, commands in applied order.
- `RecordDesync(tick)` and `Finish(MatchResult)` from `match-flow`.
- Log bytes and the exported `GameBalanceData` matching the header content hash from `cloud`.
- `MatchFactory`, `CommandProcessor`, `SimulateTick`, `SimulationStateHasher` from `board`, `commands`, `simulation`.

## Outputs
- Bytes (`MatchRecorder.ToBytes`, `MatchLogFormat.Write`) to `backend-client` and local disk.
- `MatchLogFormat.TryRead(bytes, out log, out error)` to `cloud`: malformed, truncated, duplicated or conflicting data is refused with an error.
- `MatchReplay.Run(log, balance)` returning `ReplayOutcome` (`ok`, `error`, `firstMismatchTick`, `endTick`, `gameOver`, `winner`, `finalHash`, `breaches`) to `cloud`: every checkpoint and the final hash are checked, a Win must reach game over with that winner, and replay is capped at `MatchReplay.MaxTicks`.
- `LocalMatchLogStore.Save(matchId, bytes)` to `match-flow`: keeps the newest twenty `.nwml` files; a failed write returns null and never ends the match with an exception.

## Files
- `MatchLog.cs`: the model (`header`, `setup`, `board`, `loadouts`, `draft`, `ticks`, `hashes`, `result`).
- `MatchLogFormat.cs`: `NWML` magic, `FormatVersion`, tagged length-prefixed chunks.
- `MatchRecorder.cs`: accumulates one match.
- `MatchReplay.cs`: headless replay and verification.
- `Backend/LocalMatchLogStore.cs`: local retention.

## Invariants
- A known chunk tag never changes meaning: add a new tag and keep old readers. Unknown tags are skipped.
- Bump `FormatVersion` only when framing breaks. Readable framing does not imply the same simulation; incompatible sim versions are refused, never reinterpreted.
- A command is 24 bytes in TICKS; command layout changes are format changes.
- Board and setup chunks follow the log's sim version; current verification compares both with the catalog board for a known map ID.
- Recorded suit arrays, era tables and skin IDs are preserved; skins never affect state or hashes.
- `RESULT` may be absent when parsing; replay requires it. Empty command ticks are omitted.
- Never replay concurrently in one process: simulation configuration is static.

## Status
- Done: format, recorder, replay, referee use and local retention; the assembly exists.
- Expected: stream A holds this card; no format change in wave 0. Wave 3 adds a log chunk for grid commands; wave 6 moves the referee onto Grid.

## Pressure points
- Commands are unsigned, so a client can fabricate a consistent log.
- No cross-version simulation dispatch and no replay viewer: old logs parse but need not replay.
- Static configuration serializes referee throughput.

## Tests
`NodeWar.MatchLog.Tests` guards framing, malformed input, old loadout shapes, recorder behaviour and replay hashes; `NodeWarCloud.Tests` guards referee refusals, the size limit and catalog boards; `NodeWar.Simulation.Tests` pins determinism. Nothing here checks command authorship, a replay scene or deployed Cloud Code limits.
