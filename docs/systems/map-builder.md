---
system: map-builder
summary: Desktop terrain authoring on the shared 3D grid board.
sources:
  - Assets/Scripts/Game/MapEditing/
  - Assets/Scripts/Game/MapBuilder/
  - Assets/UI/MapBuilder/
  - Assets/Tests/EditMode/MapEditing/
  - dotnet/NodeWar.MapEditing/
  - dotnet/NodeWar.MapEditing.Tests/
verified: ec7e0b8a
---

# Map builder

## Purpose
Lets authors sculpt terrain on a blank 30×30 board and inspect it from a tilted camera.

## Owns

- `Game/MapEditing/` (`NodeWar.MapEditing`, pure), its EditMode tests and the two MapEditing projects in `dotnet/`.
- `Game/MapBuilder/`, its Editor-only tools and `Assets/UI/MapBuilder/`.

## Inputs

- Terrain levels and the row-major `IGridTerrain` contract from `grid`.
- `GridBoardView` and `GridCamera` from `world-view` for display, picking and navigation.
- The existing panel settings and toolbar layout from the scene's UI document. Settings use the available `IGameSettingsStore` or in-memory defaults.

## Outputs

- `MapDocument` exposes read-only terrain and increments its revision once per operation that changes tiles.
- `TerrainEditor` applies tool strokes, reports exactly which tile IDs changed and exposes the current rectangle preview. The changed-tile list is scratch data.
- Editor menus set up the scene and launch it in Play mode.

## Files

- `MapDocument.cs`, `TerrainEditor.cs`, `LevelLabel.cs`: terrain, brushes, mirroring, history and labels.
- `MapBuilderBootstrap.cs`, `MapBuilderScreen.cs`, `MapBuilderInput.cs`: scene composition, toolbar and desktop input.
- `Editor/MapBuilderMenus.cs`, `MapBuilder.uxml` and `MapBuilder.uss`: Editor menus and toolbar.

## Invariants

- The document starts at Ocean. A rectangle takes its result from the starting tile and applies it on release.
- Each stroke visits a tile at most once. A mirror copies the tool's result. Cancellation restores the terrain from before the stroke.
- Undo records only actual changes. History is bounded by stroke count.

## Status

- Done: wave 2a adds terrain tools, brush modes, symmetry, undo and redo, display toggles and Editor launch.
- Expected: wave 2b adds districts, validation, save, admin publish and entry points.

## Pressure points

Editing supports mouse and keyboard. Scene setup requires the connected Editor.

## Tests

`NodeWar.MapEditing.Tests` exercises tools, revision tracking, brush modes, symmetry, cancellation, history and labels. Compile check covers assembly wiring. Scene setup, rendering and pointer interaction require Editor verification.
