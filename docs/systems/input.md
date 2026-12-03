---
system: input
summary: Device gestures, selection, camera control and the binding schema that turn mouse and touch into player intent.
sources:
  - Assets/Scripts/Game/Input/PointerGestureSource.cs
  - Assets/Scripts/Game/Input/GestureClassifier.cs
  - Assets/Scripts/Game/Input/GestureThresholds.cs
  - Assets/Scripts/Game/Input/GestureTarget.cs
  - Assets/Scripts/Game/Input/PaintGeometry.cs
  - Assets/Scripts/Game/Input/LassoGeometry.cs
  - Assets/Scripts/Game/Input/SelectionSystem.cs
  - Assets/Scripts/Game/Input/SelectionRules.cs
  - Assets/Scripts/Game/Input/TapRouter.cs
  - Assets/Scripts/Game/Input/ScreenMetrics.cs
  - Assets/Scripts/Game/Input/HitFlashRouter.cs
  - Assets/Scripts/Game/Core/CameraController.cs
  - Assets/Scripts/Game/Core/BoardFraming.cs
  - Assets/Scripts/Lobby/Data/InputBindings.cs
  - Assets/Scripts/Lobby/Data/GameSettingsData.cs
verified: 01aebc96
---

# Input

## Purpose
Resolves each pointer trace once into selection, camera or order intent. Without it nothing a player does reaches a command, and mouse and touch disagree.

## Owns
- `Assets/Scripts/Game/Input/` except `CommandSystem` and `InputBuffer` (`commands`) and `BotPlayer`, `BotSuitChoice` (`bots`).
- `CameraController`, `BoardFraming` in `Game/Core/`; `InputBindings`, `GameSettingsData` in `Lobby/Data/`.
- Assembly-CSharp until stream B makes `NodeWar.Input`; the two settings files target `NodeWar.Settings` (foundation).

## Inputs
- Pointer devices and UI hit tests from Unity: any event may be cancelled mid-trace.
- `SimulationState` from `simulation`: current local-match state, read only.
- Camera, local player ID and wiring from `match-flow`: `Initialize` precedes any frame; the villager count is pruned after rollback (`DropVillagersFrom`).
- `Transform[]`, `VillagerPositioner[]` from `world-view`: indexed by villager and node ID.
- Node panel from `match-ui` (`NodePanelManager`): opens and closes sheets on taps.
- Settings from `lobby-ui` (`PlayerProfile`): normalised `GameSettingsData`.
- `BoardConfig` from `board`: Core positions and grid size for camera anchors and bounds.

## Outputs
- `SelectionSystem.SelectedVillagerIDs` to `commands`, `world-view`, `match-ui`: only living, local-owned, selectable IDs.
- `CommandSystem.IssueMoveTo` calls and `PointerGestureSource` order-drag events to `commands`: one intent per trace; an empty drop cancels.
- `PointerGestureSource` events (tap, hold, double/triple, pan, paint, zoom, pointer down) and `NodeAt` to `world-view`, `match-ui`: UI-blocked traces never reach the board.
- `CameraController.POVChanged`, `ZoomChanged`, focus, zoom, shake and framing calls to `world-view`, `match-ui`, `draft`, `match-flow`: presentation only.
- `GameSettingsData`, `InputBindings` (`Normalized`, `Differ`, warnings) to `lobby-ui`, `match-ui`, `world-view`: migrated, complete bindings.

## Files
- `PointerGestureSource.cs`: Input System adapter over the classifier; publishes gesture events, takes ownership and selection filters.
- `GestureClassifier.cs`, `GestureThresholds.cs`, `GestureTarget.cs`, `ScreenMetrics.cs`: pure recognition from `PointerSample`s; thresholds in mm and seconds, 160-DPI fallback.
- `PaintGeometry.cs`, `LassoGeometry.cs`: pure stroke and membership maths, also used by paint rendering.
- `SelectionSystem.cs`, `SelectionRules.cs`: selection state; pure eligibility, resident and picking rules.
- `TapRouter.cs`: dispatches taps to selection, `commands`, camera and node panel.
- `HitFlashRouter.cs`: touch-down feedback on villager transforms.
- `CameraController.cs`, `BoardFraming.cs`: pan, zoom, quarter-turn POV, focus sessions, shake; pure framing maths.
- `InputBindings.cs`: slots, actions, defaults, warnings.
- `GameSettingsData.cs`: versioned device preferences and effective quality and frame cap (battery saver overrides without changing stored choices).

## Invariants
- Views and camera never alter simulation results.
- One action per slot; locked tap, right-click and UI grammar stays reachable.
- Villagers select on release, never press; dragging an unselected villager neither selects nor orders it.
- Binding enum values are append-only (saved by index): `LassoSelect` is shown as "Paint select"; 15 slots.
- Settings version (9) is independent of the network protocol; migration keeps explicit choices.
- Deferred node tap chains drop on cancel, UI, target or binding change without ordering; a third tap commits at once. Non-node singles fire immediately.
- Paint is a fixed-radius disc swept along capped samples (no polygon interior); the same samples drive membership and rendering. Empty capture keeps the selection.
- POV is a quarter-turn side, not a player ID; `SetPOV` moves camera, billboards and sort axis together.

## Status
- Done: classifier, selection, paint, tap routing, camera POV and framing, settings migration. Graphics defaults Low on mobile, High elsewhere. Notification and privacy preferences persist and send nothing.
- Expected: foundation moves `InputBindings`, `GameSettingsData` to `NodeWar.Settings` and `InputBuffer` to `NodeWar.Contracts`; stream B moves `HitFlashRouter` to View, routes taps and inspection through `ISheetCloser`/`INodeInspectionSource`, and adds `NodeWar.Input`. Wave 4: desktop and touch intent sources, resolver, `IWorldPicker`.

## Pressure points
Middle-drag and scroll are read from devices inside the camera, duplicating the gesture path.
Deferred tap identity and binding migration are fragile; cross-device binding persistence is unverified.
Physical timing, spacing and safe areas need device evidence.

## Tests
`NodeWar.View.Tests`: classifier traces, paint geometry, selection rules, framing, view sides. `NodeWar.Lobby.Tests`: settings, bindings and Controls migration. `compile-check` covers Unity adapters. Nothing headless sees real input delivery, the camera component or device spacing.
