---
system: match-flow
summary: Composes one match: lifecycle, tick driver choice, presentation wiring, recording, disconnect and end handling, teardown.
sources:
  - Assets/Scripts/Game/Core/
  - Assets/Scripts/Game/Debug/
  - Assets/Scripts/Settings/DefaultSettingsStore.cs
verified: 8fbc2c6e
---

# Match flow

## Purpose
The composition root of the Gameplay scene: it turns a launch into a running match and tears it down. It is the only module that knows all the others.

## Owns
- `Game/Core/` (`NodeWar.Session`), `Game/Debug/` (`NodeWar.DebugTools`) and the in-memory `Settings/DefaultSettingsStore.cs` fallback (`NodeWar.Settings`).

## Inputs
- `MatchConnection` from `netcode`: absent, or neither bot nor networked, means testing mode with no draft or recording.
- `GameBalance` and `BoardConfig` (scene-assigned), `MatchFactory` from `board`: the balance must be the shared asset the handshake advertised.
- `DraftResult` (`OnDraftComplete`, `OnDraftDisconnect`) from `draft`: placements legal and identical on both peers.
- `LockstepCore` events from `netcode`: confirmed ticks, holds, rollback, desync.
- `BotPlayer` from `bots`: evaluated before each local tick.
- `DisconnectHold`, `PresenceHeartbeat`, `RankedResultTracker`, `BackendServices` from `backend-client`: only the server resolves a ranked ending.
- `CameraController` from `world-view`, selection and gestures from `input`; draft, countdown and HUD presenters from `match-ui`; per-seat loadouts from `lobby-ui`.

## Outputs
- `SimulationState` built through `MatchFactory.Configure`/`Fill` to `simulation`, `world-view`, `match-ui` and `input`: one instance per match; `GameManager.state` is read-only to everyone but the driver.
- `ITickProvider` (`TickAlpha`, `TickSimulated`) to `world-view` and `match-ui`: raised once per tick, including catch-up ticks, with a reused log.
- `InputBuffer` to `input` and `bots`: drained once per tick.
- `IEmoteChannel` (`LocalEmoteChannel` or the core) to `match-ui`.
- `MatchLogHeader`, setup, loadouts, draft, `RecordTick`, `RecordHash`, `RecordDesync` and `Finish` to `match-log`: only confirmed ticks, one finish per match.
- Finished log bytes and ranked match ID to `backend-client`: only server-created matches report.
- Rollback view cleanup and rebinding to `world-view` and `input`.
- `MatchPresentationData` supplies hold title/line/action, ranked headline/detail/gain and refreshed local arena to `match-ui`.
- One `IGameSettingsStore` is chosen at composition: the existing profile or `DefaultSettingsStore`, whose writes remain in memory. One `WorldPicking` instance serves gestures and selection.

## Files
- `GameManager.cs`: serialized scene references and Unity callback forwarding.
- `MatchSession.cs`: installer orchestration, startup phases and lifecycle.
- `MatchWorldInstaller.cs`: input systems, board and villager views, shared picking and view bindings.
- `MatchUIInstaller.cs`: HUD stack selection, panel and gesture wiring, indicators and camera shake.
- `MatchNetworkInstaller.cs`: tick drivers, recording, rollback, holds and match endings.
- `MatchPresentationData.cs`: Backend DTO projections and local arena refresh.
- `MatchStartupSequence.cs`: engine-free startup phases and unpause decisions.
- `MatchTransitionController.cs`: reveal, board waves and countdown handoff.
- `LocalEmoteChannel.cs`: local emote sink.
- `DebugPlayerSwitch.cs`, `PlaytestDebugMath.cs`: runtime seat switch and local-only keys in Session.
- `Game/Debug/BoardVisualsBench*.cs`: independent visual bench tools.

## Invariants
- The driver stays paused until startup and countdown complete, on every entry path; unpause happens once.
- Attach the draft presenter before `DraftManager.Initialize`; cache loadouts and the local seat before destroying draft objects.
- Local and networked play share the factory and the state instance.
- Every ending converges on one recording finish and one cleanup; presentation never finishes a ranked outcome.
- After rollback, drop views and selection past the restored villager count and rebuild from state.
- Debug overrides need a local match in Playing; they install a modified balance copy, never write state, and break handshake and replay identity.
- Network matches tick at 10 per second.

## Status
- Done: draft, bot, networked and testing entry paths; recording; holds; surrender and ranked result tracking; both UI stacks selected by scene toggles.
- Done: Match UI consumes frozen interfaces and Session supplies Backend presentation data; runtime player-switch helpers live in Core.
- Done: `MatchSession` orchestrates focused plain C# installers with explicit dependencies; Session and DebugTools assembly boundaries exist.
- Expected: wave 6 moves Session onto Grid.

## Pressure points
- Three UI trees coexist and hold behaviour differs: the uGUI path has no hold overlay.
- Teardown depends on MonoBehaviour and tween lifetimes.

## Tests
`NodeWar.View.Tests` covers `MatchStartupSequence`, playtest math and handover math; components have their own suites. Compile-check types the orchestration. Unpause paths, transitions, both presenter stacks, backgrounding, return to lobby and scene wiring need Editor or device checks.
