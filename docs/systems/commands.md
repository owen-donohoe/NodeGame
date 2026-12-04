---
system: commands
summary: The command vocabulary, InputBuffer, validating CommandProcessor and eligibility from player intent to state change.
sources:
  - Assets/Scripts/Game/Input/NodeWar.Input.asmdef
  - Assets/Scripts/Game/UI/NodeWar.MatchUI.asmdef
  - Assets/Scripts/Game/Input/CommandSystem.cs
  - Assets/Scripts/Game/Simulation/InputBuffer.cs
  - Assets/Scripts/Game/Simulation/ICommandSink.cs
  - Assets/Scripts/Game/Simulation/CommandProcessor.cs
  - Assets/Scripts/Game/Simulation/Commands.cs
  - Assets/UI/Scripts/Gameplay/CommandEligibility.cs
verified: 01aebc96
---

# Commands

## Purpose
Represent player actions identically for local play, peers, bots and replay. Validation at application time stops stale or illegal intent from spending resources.

## Owns
- `Commands.cs` and `CommandProcessor.cs` in `Game/Simulation/` (`NodeWar.Simulation`).
- `Game/Simulation/InputBuffer.cs` and `ICommandSink.cs` (`NodeWar.Simulation`).
- `Game/Input/CommandSystem.cs` (`NodeWar.Input`) and `Assets/UI/Scripts/Gameplay/CommandEligibility.cs` (`NodeWar.MatchUI`).

## Inputs
- Selection and pointer gestures from `input`: `CommandSystem.Initialize(state, buffer, selection, playerID)` binds the human seat.
- `GameCommand` from `input`, `match-ui`, `bots`: enqueued on the `InputBuffer` with `issuedOnTick = state.tickCount`; the driver picks the application tick.
- `SimulationState` from `simulation`, balance via `CommandProcessor.SetBalance` from `economy`: installed before the first command.
- Ordered batch from `netcode` or `match-flow`: only types passing `CommandTypes.IsKnown`, applied before that tick, P0's before P1's.

## Outputs
- `GameCommand {type, playerID, villagerID, targetNodeID, issuedOnTick, value}`, six 32-bit values, to `netcode`, `match-log`: enum numbers are persisted.
- `InputBuffer.EnqueueCommand` and `DrainCommands()` to `netcode`, `match-flow`, `bots`: commands drain in enqueue order, once.
- `CommandProcessor.ProcessCommand(state, command, log)` to `netcode`, `match-flow`, `match-log`: validates then mutates; a refused command leaves state unchanged; only a paid respawn writes the log.
- `CommandProcessor.GetRespawnCost` to `match-ui`, `bots`: escalating, discounted food price.
- `CommandSystem.IssueMoveTo`, `OrderDragBegan`/`OrderDragHover`/`OrderDragEnded` and `MoveIssued(targetNode, ids)` to `input`, `world-view`: `MoveIssued` means queued, not applied; its ID list is a copy.
- `CommandEligibility` (equip, respawn, allocation, with refusal enums) to `match-ui`: advisory reads; the processor stays authoritative.

| Type | `value` and targets |
|---|---|
| Move | moves `villagerID` to `targetNodeID` |
| SetAllocation | owned Forge; allocation amount, positive converts |
| Equip | `villagerID`; `(int)SuitType` |
| Respawn | pays to revive dead `villagerID` |
| Recruit, ForgeMinion | Village or Workshop; `villagerID` -1, `value` 0 |
| SetAutoRecruit | Village; `villagerID` -1; absolute 0/1 |
| UpgradeFortress | `villagerID` -1; 0 materials, 1 metal |
| Collect | owned bank; `villagerID` -1; 1 start, 0 cancel |

## Files
- `Commands.cs`: `CommandType`, `GameCommand`, `CommandTypes.IsKnown`.
- `CommandProcessor.cs`: per-type validation and application, move retargeting.
- `InputBuffer.cs`: pending-command queue.
- `CommandSystem.cs`: human order production and drag preview events.
- `CommandEligibility.cs`: UI refusal reasons.

## Invariants
- Input, UI and views never mutate `SimulationState`.
- Validate ownership, state, tuning and cost before mutating; a preview authorises nothing.
- A new type needs a processor case, `IsKnown` and serializer and log acceptance in one commit.
- A refused move keeps the existing order; an order during combat changes intent only.

## Status
- Done: nine command types plus `None`; shared eligibility for node actions through `economy`.
- Done: the buffer and sink compile in Simulation, human command production in Input, and eligibility presentation in MatchUI.
- Expected: wave 3 adds a grid command carrying destinations.

## Pressure points
- `value` is overloaded per type.
- `CommandEligibility` mirrors processor checks and can drift.
- A field change touches the wire, the log and the protocol version.

## Tests
`dotnet test dotnet/NodeWar.sln`: refusal, eligibility, serializer and log round-trip, unknown-type, lockstep and replay tests. They cannot see pointer routing or whether either UI tree offers an action.
