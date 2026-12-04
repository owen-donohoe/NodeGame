---
system: grid
summary: Pure tile maps, district footprints, placement legality and deterministic neighbour routes.
sources:
  - Assets/Scripts/Game/Grid/
  - Assets/Tests/EditMode/Grid/
  - dotnet/NodeWar.Grid/
  - dotnet/NodeWar.Grid.Tests/
verified: 09932ff9
---

# Grid

## Purpose
Build the same tile board, district graph and routes from a map and ordered placements on every platform.

## Owns
- `Assets/Scripts/Game/Grid/`, assembly `NodeWar.Grid` (pure, references nothing).
- `Assets/Tests/EditMode/Grid/`, `dotnet/NodeWar.Grid/` and `dotnet/NodeWar.Grid.Tests/`.

## Inputs
- `GridMap` and `GridRules` from callers: trusted construction throws on broken contracts; rules are per-instance and remain unchanged during board use.
- Remote map bytes enter only through `GridMapFormat.TryRead`: malformed content is refused with an error before a board is exposed.

## Outputs
- `GridBoard.Create`, `Check` and `Place`: homes have seat-ordered IDs; neutrals follow file order; construction copies map arrays; legal placements flatten land tiles, write footprints and rebuild the graph.
- `NeighbourGraph` and `Link`: ascending neighbours, pair-sorted links, fixed door choices and readonly links with `RouteLength` and `RouteTile`; third districts end search branches.
- `IGridTerrain` to `map-builder` and `world-view`: read-only dimensions and heights indexed by row-major tile ID. The board and map document implement it.
- `GridMapFormat.Write` and `TryRead`: versioned little-endian bytes, validated dimensions, terrain, types, seats, teams and board legality.
- `GridMapHasher.Hash` and `GridBoardHasher.Hash`: integer FNV fingerprints, distinguishing null and empty arrays.

## Files
- `IGridTerrain.cs`, `TerrainLevel.cs`, `Gate.cs`, `DistrictLayout.cs`, `GridRules.cs`: terrain, door layouts and instance configuration.
- `GridMap.cs`, `GridMapFormat.cs`, `GridMapHasher.cs`: map data, wire format and identity.
- `PlacedDistrict.cs`, `GridBoard.cs`, `GridBoardHasher.cs`: footprints, ordered refusals, flattening, trial reachability and board identity.
- `Link.cs`, `NeighbourGraph.cs`: deterministic integer Dijkstra and adjacency queries.

## Invariants
- No engine, clock, random or non-integer arithmetic; array/list iteration only.
- Border tiles are doors unless gates are explicit. Gate access is stored but ignored by routing in W1.
- Authored homes and neutrals seed the graph as a batch. Final footprints and open doors must be legal; with multiple districts, every district needs a link and all homes must share one graph component.
- Runtime placement refuses OffMap, BadTerrain, Overlap, NoOpenDoor, NoLink, then CutsHome; a refused trial leaves the board untouched.
- Route cost orders searches, with tile-index queue ties and strictly lower-cost predecessor replacement. Doors break arrival ties by target then source tile.
- The link cap counts walking tiles, excluding doors. Blocking bodies cannot support diagonal corners except at gates.

## Status
- Done: W1 delivers maps, layouts, placement, neighbour routes, hashing and headless tests beside `simulation` and `board`.
- Done: wave 2a exposes terrain to the shared grid view and builder.
- Expected: wave 2b adds district authoring; wave 3 adds `IMatchModel`, units and commands.

## Pressure points
- The cheapest route may exceed the tile cap while a costlier route fits; W1 refuses that link.
- `GridBoard.Map` and layout gates remain mutable API objects; callers must treat board-owned map data and rules as read-only.
- Separate neutral components are allowed if every district has a link; runtime placement preserves reachability to every previously reachable home.

## Tests
`dotnet test dotnet/NodeWar.sln`: format refusals, placement order, gates, flattening, home cuts, routing, seats, rebuild/replay determinism and a pinned board hash. Unity compile checks cover types; Editor import, scene wiring and cross-platform CI execution remain separate checks.
