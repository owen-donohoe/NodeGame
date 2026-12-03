---
system: world-view
summary: Read-only world presentation: board and water, district and unit art, movement, routes, status, outlines and event feedback.
sources:
  - Assets/Scripts/Game/Debug/BoardVisualsBench.cs
  - Assets/Scripts/Game/Debug/BoardVisualsBenchDraft.cs
  - Assets/Scripts/Game/View/
  - Assets/Scripts/Game/UI/Selection/
  - Assets/Scripts/Game/UI/Worldspace/
  - Assets/Resources/UI/PaintCoverage.shader
  - Assets/Resources/Water/
  - Assets/Resources/Board/NodeWarPlinth.shader
  - Assets/Art/Board/Plinth.fbx
  - tools/blender/make_plinth.py
verified: 01aebc96
---

# World view

## Purpose
Renders match state as a readable board without changing results, with movement, previews and picking geometry that hold up under input delay and rollback.

## Owns
- `Game/View/`, `Game/UI/Selection/`, `Game/UI/Worldspace/`, water, plinth and paint shaders and art, the `BoardVisualsBench` files in `Game/Debug/`.
- `Outline/` is `NodeWar.View.Outline`; the rest is Assembly-CSharp until stream B makes `NodeWar.View` and `NodeWar.View.Water`.

## Inputs
- `SimulationState`, `TickEventLog` from `simulation`: read only; arrays may shrink or be restored; the log is reused, so copy what you keep.
- `ITickProvider` (`TickAlpha`, `TickSimulated`) from `match-flow`, driven by `netcode` in networked play.
- Initialization, shared settings instances and rollback cleanup from `match-flow`.
- Gesture events, selection, picking and camera `POVChanged` from `input`.
- `MoveIssued` and order-drag events from `commands`: queued, not yet applied.
- Node inspection from `match-ui` (`NodePanelManager.NodeInspected`).
- `BoardConfig`, terrain from `board`; `DraftPlacement[]` from `draft`.
- Reduced motion and graphics quality from `lobby-ui` (`PlayerProfile`).

## Outputs
- Villager transforms, `VillagerPositioner[]`, outline groups to `input`: indexed by ID; picking matches what is drawn.
- `IndicatorDirector.Active`, `IndicatorPlacement`, `IndicatorSettings` to `match-ui`: debounced, view-only indicators.
- `StructurePresentation`, `BreachTempoMath`, `DisconnectPresentation`, `PlayerColors`, `ViewSide` to `match-ui`, `input`, `draft`: pure display facts.
- `DistrictVisualTable`, `DistrictFallback`, `DistrictFallbackArt` to `ui-art`, `match-ui`, `lobby-ui`: shared district art with a fallback when missing.
- `WaterSurfaceView`, `WaterQuality`, `PlinthFactory`/`PlinthLayout` to `lobby-ui`, `match-ui`: reusable water and plinths; `Apply` refreshes quality.
- `BoardTerrainView.ShowDraft`/`ShowMatch`, `SortHeight`, `SpriteDepthSorter` to `draft`, `match-flow`: drafting outlines, then rising plinths.
- Nothing ever writes simulation state.

## Files
- `NodeView`, `NodePresentation`: node binding, highlight, district animation.
- `VillagerView`, `VillagerPositioner`, `Villager*Math`, `VillagerTouchTarget`: unit art, standing slots, flash, swing, picking.
- `MovementPathRenderer`, `PathCurve`, `RouteCurveCache`, `OrderPresentation`, `RouteReveal`, `OpponentRoute*`: routes from state; enemy routes revealed only near local territory.
- `PendingOrderView`, `PendingOrderTracker`: queued-move and drag previews until accepted, invalidated or timed out.
- `IndicatorDirector`, `ScreenShakeDirector`: tick-driven indicators and shake; disposable.
- `OutlineDriver`, `Outline/`: the driver alone sets intents; mask and composite passes draw them.
- `BoardTerrainView`, `TerrainPresentation`, `Plinth*`, `Water/`: ground, shore fields, mesh, quality tiers.
- `DistrictVisual*`, `BoardArtPlacer`, `BoardArtRules`, `Billboard`, `ViewSide`: art placement and camera-facing sorting.
- `UI/Selection/` (paint overlay, armed cue), `UI/Worldspace/` (health, claim, breach bars, bank pips).

## Invariants
- Walking and route drawing share curve shape and leg boundaries; interpolation anchors to `movePath[movePathIndex]`, including reversal.
- `PathCurve` uses shared scratch state: copy retained geometry.
- Hidden enemy route tails never influence visible grouping; there is no general fog of war.
- Outline style order is priority; IDs are allocated only while a style is set. The renderer feature stays installed in both `Mobile_Renderer` and `PC_Renderer`.
- Sprites tilt; canvases and floor items do not. Re-sort on POV or art changes, not per frame.
- Water is opaque, sorts below the board, and bakes drop stale results; teardown fences bakes. Reduced motion snaps plinth rise and swing.

## Status
- Done: district, unit, route, outline, indicator, paint, plinth and two-tier water presentation; draft-board bench in editor and development builds.
- Expected: stream B moves `HitFlashRouter` in, folds `Selection/` and `Worldspace/` into View, rebinds `OutlineDriver` to `INodeInspectionSource`, adds the asmdefs. Wave 4: tile view reading state by ID; wave 6 deletes node and villager views.

## Pressure points
Per-tick state diffs miss damage cancelled by healing.
POV, bounds and rollback invalidation span several visual systems.
Outline installation and prefab wiring are invisible to compilation; paint fill and icon overlap need device checks.

## Tests
`NodeWar.View.Tests`: view maths, shore fields and mesh, water presets, plinths, routes, pending orders, indicators. `Assets/Tests/EditMode/Outline/` (editor only): outline lifecycle and priority. `compile-check` types components; rendering and scene wiring need the Editor or a device.
