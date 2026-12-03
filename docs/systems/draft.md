---
system: draft
summary: Turn-based district placement rules and orchestration that produce the agreed board before real-time play.
sources:
  - Assets/Scripts/Game/Simulation/DraftState.cs
  - Assets/Scripts/Game/Simulation/PlacementLegality.cs
  - Assets/Scripts/Game/Core/DraftManager.cs
  - Assets/Scripts/Game/UI/IDraftPresenter.cs
  - Assets/Scripts/Lobby/Data/LoadoutMatchSetup.cs
  - Assets/Scripts/Game/Network/DraftSerializer.cs
verified: e4776c89
---

# Draft

## Purpose
Let both players place districts on the shared map before ticks begin, with identical results on both machines. Without it there is no match board.

## Owns
- `Game/Simulation/DraftState.cs` (`NodeWar.Simulation`).
- `Game/Core/DraftManager.cs` (`NodeWar.Session`; Assembly-CSharp until integration); the presenter contract belongs to `match-ui`.

## Inputs
- `BoardConfig` and `PlacementLegality` from `board`: map agreement (`MatchSetup`) has passed before any draft packet is honoured.
- `NetworkManager` and `DraftSerializer` packets from `netcode`: ready, loadout, placement and ack; repeats are harmless.
- `LoadoutData` from `lobby-ui` via `match-flow`; `LoadoutMatchSetup.DistrictPool`/`DraftedSuits`/`DraftedDistricts` skip blanks, invalid and duplicate types.
- `DraftManager.Initialize(config, netManager, playerID, networked, botMatch, camera, cell prefab, loadout, terrain)` and `SetDraftUI` from `match-flow`.
- `IDraftInteraction` forwards local placement and highlight requests; `IDraftPresenter.TryGetPendingPlacement` reports a parked unconfirmed choice, never mid-drag. Presenter and camera must be attached before initialization.

## Outputs
- `OnDraftComplete(DraftResult{placements})` to `match-flow`, feeding `board`'s builder: every placement legal, in order; networked completion waits for outstanding acks, and the manager stops polling the shared inbound queue.
- `OnDraftDisconnect` to `match-flow`.
- `IDraftPresenter` calls (`Initialize`, `ShowWaiting`, `ShowInitialReveal`, `SweepIn`/`SweepOut`, `UpdateTimer`, `OnTurnChanged`, `OnPlacementConfirmed`, `GetPersistentPlacements`) to `match-ui`: the presenter draws, never decides rules; persistent placement objects outlive it.
- `IDraftInteraction` (`IsLocalPlayerTurn`, highlight, placement and grid/world conversion) to `match-ui`; `State`, `LocalPlayerID` and per-seat loadouts to `match-flow`.
- `DraftState` queries (`CanPlace`, `LegalCells`, `IsPlayable`, `FindNearestLegalCell`, `ChooseTimeout`) and `DraftPlanner.TestingPlacements(board)` to `match-ui`, `match-flow`: only legal cells.
- `DraftPlacement {playerID, districtType, gridX, gridZ, wasTimeout}` to `netcode`, `match-log`, `board`: carries district identity, not pick index.

## Files
- `DraftState.cs`: phases, `DraftPick`, `DraftPlacement`, turns, acceptance, timeout choice, `DraftPlanner`, `DraftResult`.
- `DraftManager.cs`: phases, turn clock, networking, retries, bot turns.
- `Game/UI/IDraftPresenter.cs`: MatchUI screen contract; `DraftManager` consumes it.
- Also read: `LoadoutMatchSetup.cs` and `DraftSerializer.cs`, under the `lobby-ui` and `netcode` folders.

## Invariants
- No placement before map and rules agreement.
- Every path (local, received, parked, timeout, bot, highlight) asks `PlacementLegality`.
- A refused choice consumes nothing; an unplaceable pick is skipped; drafting ends when neither player has a playable pick.
- P0 places first. Turn clocks stay outside simulation.
- `AcceptLocal`/`AcceptReceived` check pick and cell only; the caller guards phase, seat and turn.
- A timeout takes a still-legal parked piece, else the lowest playable pick on a cell seeded from `turnNumber * 7919 + playerID * 31`; the active peer transmits the result.
- Human pools come only from the loadout; bots use map base pools plus configured bot districts.

## Status
- Done: networked, local and bot drafts with both presenters; repeated timeouts disconnect.
- Done: `DraftManager` implements `IDraftInteraction`; both presenters consume it, and required draft collaborators fail during initialization.
- Expected: integration adds the Session/MatchUI asmdefs; `DraftSerializer` remains stream A-owned.

## Pressure points
- `DraftManager` mixes retries, clocks, bot choice and world objects.
- The destructive inbound queue is shared with gameplay, so handoff order matters.
- Duplicate district picks resolve to the first unspent match.

## Tests
`DraftLegalityTests`, board setup and draft wire tests in `dotnet test dotnet/NodeWar.sln`. `DraftManager`, presenters, parked-piece input and the network handoff need Unity.
