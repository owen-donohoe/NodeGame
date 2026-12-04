---
system: board
summary: Map identity, terrain, placement legality, tick-0 construction, balance assets and content hashes.
sources:
  - Assets/Scripts/Game/Config/
  - Assets/Scripts/Game/Simulation/BalanceHasher.cs
  - Assets/Scripts/Game/Simulation/BoardConfigData.cs
  - Assets/Scripts/Game/Simulation/BoardHasher.cs
  - Assets/Scripts/Game/Simulation/DistrictRoster.cs
  - Assets/Scripts/Game/Simulation/MapAuthoringRules.cs
  - Assets/Scripts/Game/Simulation/MatchFactory.cs
  - Assets/Scripts/Game/Simulation/MatchSetup.cs
  - Assets/Scripts/Game/Simulation/PlacementLegality.cs
  - Assets/Scripts/Game/Simulation/PremadeMaps.cs
  - Assets/Scripts/Game/Simulation/ShoalPath.cs
verified: 401b706d
---

# Board

## Purpose
Make live peers, replay, referee and rig start from the same legal board. Without it, placements refer to different terrain and logs cannot be replayed.

## Owns
- The `Game/Simulation/` files below (`NodeWar.Simulation`).
- `Game/Config/` (`NodeWar.Config`), with asset migration in Editor-only `NodeWar.Config.Editor`.

## Inputs
- `DraftPlacement[]` from `draft`: legal under `PlacementLegality`; `RequireBuildable` throws `ArgumentException` before mutating otherwise.
- `PlayerSetup[]` (suit and district ints plus era tables) from `draft` choices via `match-flow`, `match-log` or `bots`: resolved from loadout IDs by the caller.
- `GameBalanceData` from `economy`: loaded by `GameBalance.LoadShared()`.
- Map ID and received `MatchSetup` from `netcode`: unknown or mismatched content is refused.

## Outputs
- `MatchFactory.Configure(balance, board)` to `match-flow`, `match-log`, `bots`: installs process statics; call before building or ticking.
- `MatchFactory.Build`/`Fill` giving tick-0 `SimulationState` to `match-flow`, `match-log`, `bots`: the one recorded-match builder; node IDs ascend in cell order, links join orthogonal node cells, only Cores start owned.
- `ResolveTerrain`, `CellToNode`, `NodeToCell`, `ShoalPath` to `world-view`, `draft`: sparse mapping and the terrain raised during and after draft.
- `BoardConfigData` and `PremadeMaps.Catalog` (`IBoardCatalog`, shipped `hourglass-01`) to `draft`, `netcode`, `match-log`, `cloud`, `bots`: a fresh copy per lookup.
- `MatchSetup {MapId, BoardHash, SimulationVersion, BalanceHash}`, `Verify` to `netcode`, `match-log`.
- `BoardHasher.Hash`, `BalanceHasher.Hash` to `netcode`, `match-log`, `cloud`, `backend-client`: equal content, equal integer.
- `PlacementLegality.CanPlace`/`IsDraftable`, `DistrictRoster.IsActive`, `MapAuthoringRules` to `draft`, `netcode`, `match-log`, `world-view`, `cloud`: the shared acceptance rules.
- `Config.BoardConfig` (`MapId`, shipped `Data`, spacing, camera bounds, draft timing, bot pools) to `match-flow`, `draft`, `world-view`, `lobby-ui`: an unknown ID throws.

## Files
- `MatchFactory.cs`: `PlayerSetup`, tick-0 construction, cell mapping, Core lookup.
- `BoardConfigData.cs`: plain map data; cells are row-major `z * gridCols + x`.
- `PremadeMaps.cs`: catalog and shipped map.
- `MapAuthoringRules.cs`: board, draft and authored-map validation.
- `PlacementLegality.cs`, `DistrictRoster.cs`: placement predicate and active district set.
- `ShoalPath.cs`: derived shoals and connecting filler.
- `MatchSetup.cs`, `BoardHasher.cs`, `BalanceHasher.cs`: identity and hashes.
- `Config/BoardConfig.cs`, `Config/GameBalance.cs`: Unity assets over plain data.
- `Config/Editor/`: asset migration.

## Invariants
- Every node reaches the Core after drafting; Ocean and DeepLake never carry nodes.
- Terrain numbers and active district numbers are persisted; retired values get no alias.
- New board data reaches `BoardHasher` and the log; new tuning reaches `BalanceHasher` and the server export.
- Changed tick-0 construction needs a simulation version bump.

## Status
- Done: terrain maps with one shipped map, deterministic filler, validated builder, identity hashes.
- Done: Config and its Editor tools have assembly boundaries.
- Expected: W1 delivered `NodeWar.Grid` beside this module; W2 adds its map builder; W6 moves referee and session to Grid.

## Pressure points
- Statics from `Configure` forbid concurrent matches; the referee serialises replay.
- `Configure` and `Build` are separate calls a caller can omit.
- Sparse cell and node IDs are easy to confuse.

## Tests
`dotnet test dotnet/NodeWar.sln`: terrain, legality, factory, setup, hasher, release-content, baseline and replay tests. They cannot see Unity asset wiring or map presentation.
