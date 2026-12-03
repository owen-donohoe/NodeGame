---
system: input
summary: Device gestures, selection and command intent, isolated from world rendering and match UI by contracts.
sources:
  - Assets/Scripts/Game/Input/
verified: 9e11f882
---

# Input

## Purpose
Resolves each pointer trace once into selection, camera or order intent. Without it nothing a player does reaches a command, and mouse and touch disagree.

## Owns
- `Game/Input/` except `BotPlayer` and `BotSuitChoice` (`bots`); command construction is described by `commands`.
- `NodeWar.Input`, referencing Simulation, Contracts and Settings plus Unity input and UI assemblies. Bots remain in this assembly until integration moves them.

## Inputs
- Pointer devices and UI hit tests from Unity: any event may be cancelled mid-trace.
- `SimulationState` from `simulation`: current local-match state, read only; initialization precedes interaction.
- `IWorldPicking` from `world-view`: collider IDs, unresolved as -1, and node-position lookup for paint fallback.
- Villager `Transform[]` from `world-view`, indexed by ID: pointer ranking uses drawn centres; composition refreshes arrays on spawn and rollback.
- `IOrderFeedback` from `world-view`: acknowledges queued destinations.
- `ICameraGestures` and `INodeInspector` from composition: camera gestures and sheet opening/closing, with required collaborators bound before interaction.
- Optional `IGameSettingsStore` from composition: initial pointer settings, defaults when absent; `ApplySettings` preserves live binding changes.

## Outputs
- `SelectionSystem.SelectedVillagerIDs` to `commands`, `world-view`, `match-ui`: living, local-owned, selectable IDs; `DropVillagersFrom` prunes rollback IDs.
- `CommandSystem.IssueMoveTo`, order-drag events and copied `MoveIssued` IDs to `world-view`: queued intent, never confirmation of application. Commands enter `InputBuffer` with the issuing tick.
- `PointerGestureSource` events (tap, hold, double/triple, pan, paint, zoom, pointer down) and `NodeAt` to `world-view`, `match-ui`: UI-blocked traces never reach the board.
- `TapRouter` arbitrates selection, movement, inspection and camera gestures through the supplied contracts.

## Files
- `PointerGestureSource`: Input System adapter over `GestureClassifier`, with picking, ownership and selection filters.
- `GestureClassifier`, `GestureThresholds`, `GestureTarget`, `ScreenMetrics`: recognition from pointer samples; physical thresholds and 160-DPI fallback.
- `PaintGeometry`, `LassoGeometry`: stroke and membership maths shared with paint rendering.
- `SelectionSystem`, `SelectionRules`: eligibility, resident selection, projected paint membership and picking priorities.
- `CommandSystem`, `TapRouter`: command intent and tap arbitration.
- `IWorldPicking`, `IOrderFeedback`, `ICameraGestures`, `INodeInspector`, `ISheetCloser`, `INodeInspectionSource`: presentation seams.

## Invariants
- Input never writes simulation state; all changes are commands.
- One action per slot; locked tap, right-click and UI grammar stays reachable.
- Villagers select on release; dragging an unselected villager neither selects nor orders it.
- Deferred node tap chains drop on cancel, UI, target or binding change without ordering; a third tap commits at once. Non-node singles fire immediately.
- Paint sweeps a fixed-radius disc over capped samples, with no polygon interior. Empty capture keeps the selection.
- Overlapping villagers rank by projected centre distance, then ID, independently of physics hit order.

## Status
- Done: classifier, selection, paint, tap routing and presentation contracts; `NodeWar.Input` has no View, Session or MatchUI dependency. Settings live in `NodeWar.Settings`; camera and hit feedback live under View; `InputBuffer` remains Simulation.
- Expected: integration moves bots into their own assembly. Wave 4 adds desktop and touch intent sources and a resolver.

## Pressure points
Deferred tap identity and binding migration are fragile; cross-device persistence is unverified.
Physical timing, spacing and safe areas need device evidence.

## Tests
`NodeWar.View.Tests`: classifier traces, paint geometry and selection rules. `NodeWar.Lobby.Tests`: settings and bindings. `compile-check` verifies assembly boundaries and Unity adapters; real input delivery needs device checks.
