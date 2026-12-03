---
system: match-flow
summary: Composes one match: lifecycle, tick driver choice, presentation wiring, recording, disconnect and end handling, teardown.
sources:
  - Assets/Scripts/Game/Core/EmoteRateLimiter.cs
  - Assets/Scripts/Game/Core/EmoteType.cs
  - Assets/Scripts/Game/Core/FrameRateCap.cs
  - Assets/Scripts/Game/Core/GameManager.cs
  - Assets/Scripts/Game/Core/ICountdownPresenter.cs
  - Assets/Scripts/Game/Core/IEmoteChannel.cs
  - Assets/Scripts/Game/Core/ITickProvider.cs
  - Assets/Scripts/Game/Core/LocalEmoteChannel.cs
  - Assets/Scripts/Game/Core/MatchStartupSequence.cs
  - Assets/Scripts/Game/Core/MatchTransitionController.cs
  - Assets/Scripts/Game/Core/TickRunner.cs
  - Assets/Scripts/Game/Debug/
verified: 01aebc96
---

# Match flow

## Purpose
The composition root of the Gameplay scene: it turns a launch into a running match and tears it down. It is the only module that knows all the others.

## Owns
- `Game/Core/` files in `sources` and `Game/Debug/` (the board bench scripts there are `world-view`'s). Assembly-CSharp until integration; targets `NodeWar.Session` and `NodeWar.DebugTools`.

## Inputs
- `MatchConnection` from `netcode`: absent, or neither bot nor networked, means testing mode with no draft or recording.
- `GameBalance` and `BoardConfig` (scene-assigned), `MatchFactory` from `board`: the balance must be the shared asset the handshake advertised.
- `DraftResult` (`OnDraftComplete`, `OnDraftDisconnect`) from `draft`: placements legal and identical on both peers.
- `LockstepCore` events from `netcode`: confirmed ticks, holds, rollback, desync.
- `BotPlayer` from `bots`: evaluated before each local tick.
- `DisconnectHold`, `PresenceHeartbeat`, `RankedResultTracker`, `BackendServices` from `backend-client`: only the server resolves a ranked ending.
- `CameraController`, selection and gesture components from `input`; draft, countdown and HUD presenters from `match-ui`; per-seat loadouts from `lobby-ui`.

## Outputs
- `SimulationState` built through `MatchFactory.Configure`/`Fill` to `simulation`, `world-view`, `match-ui` and `input`: one instance per match; `GameManager.state` is read-only to everyone but the driver.
- `ITickProvider` (`TickAlpha`, `TickSimulated`) to `world-view` and `match-ui`: raised once per tick, including catch-up ticks, with a reused log.
- `InputBuffer` to `input` and `bots`: drained once per tick.
- `IEmoteChannel` (`LocalEmoteChannel` or the core) and `EmoteRateLimiter` to `match-ui`.
- `MatchLogHeader`, setup, loadouts, draft, `RecordTick`, `RecordHash`, `RecordDesync` and `Finish` to `match-log`: only confirmed ticks, one finish per match.
- Finished log bytes and ranked match ID to `backend-client`: only server-created matches report.
- Rollback view cleanup and rebinding to `world-view` and `input`.

## Files
- `GameManager.cs`: composition, phases, view spawning, recording, holds, endings.
- `TickRunner.cs`: local driver; `CommandsApplied`, `HashComputed`.
- `ITickProvider.cs`, `IEmoteChannel.cs`, `EmoteType.cs`: shared presentation contracts.
- `MatchStartupSequence.cs`: PreDraft, Drafting, PostDraft, Countdown, Playing; engine-free.
- `MatchTransitionController.cs`, `ICountdownPresenter.cs`: reveal, board waves, countdown handoff.
- `LocalEmoteChannel.cs`, `EmoteRateLimiter.cs`, `FrameRateCap.cs`: emote path and frame cap.
- `Debug/DebugPlayerSwitch.cs`, `PlaytestDebugMath.cs`: seat switch and local-only debug keys.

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
- Expected: foundation moves the contract types out of `Core/` and adds the tick drivers in Net; stream D delivers `MatchSession` as a plain C# root with `GameManager` delegating and its serialized fields unchanged; integration adds the asmdefs; wave 6 moves Session onto Grid.

## Pressure points
- `GameManager` mixes lifecycle, view spawning, recording and backend endings in one very large class.
- Three UI trees coexist and hold behaviour differs: the uGUI path has no hold overlay.
- Teardown depends on MonoBehaviour and tween lifetimes.

## Tests
`NodeWar.View.Tests` covers `MatchStartupSequence`, playtest math and handover math; components have their own suites. Compile-check types the orchestration. Unpause paths, transitions, both presenter stacks, backgrounding, return to lobby and scene wiring need Editor or device checks.
