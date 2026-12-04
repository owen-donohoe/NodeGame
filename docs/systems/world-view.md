---
system: world-view
summary: Read-only world presentation: board, camera, water, units, routes, status, picking and event feedback.
sources:
  - Assets/Scripts/Game/Debug/BoardVisualsBench.cs
  - Assets/Scripts/Game/Debug/BoardVisualsBenchDraft.cs
  - Assets/Scripts/Game/View/
  - Assets/Resources/UI/PaintCoverage.shader
  - Assets/Resources/Water/
  - Assets/Resources/Board/NodeWarPlinth.shader
  - Assets/Art/Board/Plinth.fbx
  - tools/blender/make_plinth.py
verified: 09932ff9
---

# World view

## Purpose
Renders match state as a readable board without changing results, with movement, previews and picking geometry that hold up under input delay and rollback.

## Owns
- `Game/View/`, including `Selection/`, `Worldspace/`, camera and hit feedback; water, plinth and paint shaders and art; the `BoardVisualsBench` files in `Game/Debug/`.
- `NodeWar.View`, `NodeWar.View.Outline`, `NodeWar.View.Water`, `NodeWar.View.Grid` and Editor-only `NodeWar.View.Editor`; benches compile in `NodeWar.DebugTools`.

## Inputs
- `SimulationState`, `TickEventLog` from `simulation`: read only; arrays may shrink or be restored; the log is reused, so copy retained events.
- `ITickProvider` from `match-flow`: tick interpolation and events, driven by `netcode` in networked play.
- Initialization, shared settings and rollback cleanup from composition.
- Gesture events, selection and order-drag/queued-order events from `input`.
- `INodeInspectionSource.NodeInspected` from `match-ui`: inspected-node outlines without sheet visibility coupling.
- `BoardConfig`, terrain from `board`; `DraftPlacement[]` from `draft`.
- Optional `IGameSettingsStore` for terrain and routes; `WaterQuality.Bind` supplies the shared water settings store. Defaults apply before binding; bound preferences are read live.
- Read-only `IGridTerrain` from `grid` or `map-builder`, with changed tile IDs forwarded by the editor.
- `IGridTerrain` from `grid` and `map-builder`: dimensions and row-major tile heights for the 3D board.
- `IShoreReadiness` for water uploads: board terrain supplies itself; standalone lobby water supplies `AlwaysShoreReady.Instance`.

## Outputs
- `WorldPicking : IWorldPicking` to `input`: collider identity and node positions, unresolved IDs as -1; constructed with ID-indexed node positioners.
- `OrderFeedback : IOrderFeedback` to `input`: destination highlights; requires an ID-indexed, complete node-view array.
- Villager transforms and node positioners to composition and presentation; composition refreshes bindings on spawn and rollback.
- `CameraController` (`ICameraGestures`, POV/zoom events, framing, focus and shake) to input, draft and match UI: presentation only.
- `IndicatorDirector.Active`, placement/settings, `StructurePresentation`, `BreachTempoMath`, `DisconnectPresentation`, `PlayerColors`, `ViewSide`, `DistrictInfoFacts` to match UI and lobby.
- `WaterSurfaceView.Initialize(IShoreReadiness, ...)`, `WaterQuality.Bind`/`Apply`, graphics tiers and plinth helpers to lobby and composition.
- `GridBoardView` and `GridCamera` to `map-builder`: animated columns, water, overlays, picking and board navigation.
- `BoardTerrainView.ShowDraft`/`ShowMatch`, `SortHeight`, `SpriteDepthSorter` to draft and composition.

## Files
- `WorldPicking`, `OrderFeedback`, `HitFlashRouter`, `OutlineDriver`: picking, feedback and inspection adapters.
- `Grid/`: `GridBoardView`, `GridOverlays`, `GridCamera` and the pure `GridRayWalk` picker.
- `CameraController`, `BoardFraming`: camera control and pure framing maths.
- `NodeView`, `NodePresentation`, `VillagerView`, `VillagerPositioner`, villager maths and touch targets: district and unit presentation.
- `MovementPathRenderer`, curves/caches, order presentation, route reveal and pending orders: actual and provisional routes.
- `IndicatorDirector`, `ScreenShakeDirector`: disposable tick-driven cues.
- `BoardTerrainView`, `TerrainPresentation`, plinths and `Water/`: ground, shore fields, water mesh, materials, graphics tiers and water sorting order.
- `Selection/`, `Worldspace/`: paint overlay, armed cue, health/claim/breach bars and bank pips; namespaces and script identities are preserved.

## Invariants
- View never writes simulation state.
- Walking and routes share curve geometry; copy retained `PathCurve` scratch data.
- Hidden enemy route tails never influence visible grouping; there is no general fog of war.
- Only `OutlineDriver` sets outline intents; IDs exist only while a style is set.
- Sprites tilt; canvases and floor items do not. Re-sort on POV or art changes.
- Water sorts below the board. Stale bakes are discarded, uploads wait for shore readiness and teardown fences workers. Reduced motion snaps plinth rise and swing.

## Status
- Done: presentation adapters, inspection contract, settings injection, selection/worldspace moves and the Water assembly; Water has no outer View or Lobby dependency.
- Done: View references only the permitted lower modules, UIArt and shared tween extensions.
- Done: wave 2a adds the shared 3D grid board and desktop camera.
- Expected: wave 4 layers match presentation onto the grid; wave 6 deletes node and villager views.

## Pressure points
Per-tick state diffs miss damage cancelled by healing. POV, bounds and rollback invalidation span several visual systems.
View.Grid maps grid levels to Simulation's `TerrainType` for reused water until wave 6.
Outline installation, prefab wiring, paint fill and icon overlap need Editor/device checks.

## Tests
`NodeWar.View.Tests`: view maths, framing, grid ray picking, shores, water presets, plinths, routes, pending orders and indicators. Editor outline tests cover lifecycle and priority. `compile-check` verifies components and assembly edges; rendering needs Editor/device checks.
