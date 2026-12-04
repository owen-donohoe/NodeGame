---
system: netcode
summary: Exchanges tick commands and state hashes between two peers, agrees match setup, hides link disruption and carries emotes.
sources:
  - Assets/Scripts/Game/Network/
  - Assets/Scripts/Contracts/BuildIdentity.cs
  - Assets/Scripts/Contracts/ITickProvider.cs
  - Assets/Scripts/Contracts/INetworkServices.cs
  - dotnet/NodeWar.Network.Tests/
verified: 01aebc96
---

# Netcode

## Purpose
Deterministic lockstep between two peers: the wire carries commands and state hashes, never state. Without it there is no networked match, setup agreement or ranked connection.

## Owns
- `Game/Network/` (`NodeWar.Net`, pure), its `Unity/` adapters (`NodeWar.Net.Unity`), and `dotnet/NodeWar.Network.Tests/`.
- `Unity/MatchConnection.cs` carries cross-scene launch data; `BuildIdentity` belongs to Contracts.

## Inputs
- `SimulationState`, `SimulateTick`, `SimulationStateHasher`, `SimulationState.CopyFrom` from `simulation`: state is already built; copy and hash cover every replicated field.
- `InputBuffer` of local `GameCommand`s from `commands`.
- `GameBalance` (content hash), `IBoardCatalog` and `SimulationVersion.Current` from `board` and `simulation`: identify what this build plays.
- `time`, `realTime`, delta times and `Unpause` from `match-flow`: monotonic seconds; the core reads no Unity clock.
- Start requests (LAN address or Relay join code) from `lobby-ui`.
- `INetworkServices` from composition through `NetworkManager.UseServices`: required before transport startup; Backend supplies the adapter without a Net-to-Backend dependency.
- `LoadoutData` and draft placements from `draft` and `lobby-ui`: serialized for the peer.

## Outputs
- `ITickDriver : ITickProvider` to `match-flow`: `Advance`, `Unpause`, tick interpolation and events; `LocalTickDriver` runs local commands/bot evaluation, `LockstepCore` runs network ticks and `IEmoteChannel`. P0 commands apply before P1.
- `CommandsApplied(preTick, batch)` and `HashComputed(postTick, hash)` to `match-log` via `match-flow`: confirmed ticks only.
- `TickSimulated(TickEventLog)` to `world-view` and `match-ui`: once per displayed tick; replay of a speculative span repeats no cues. The log is reused, so copy what is kept.
- `RolledBack(confirmedVillagerCount)`, `SpeculationChanged`, `HoldStarted`, `HoldEnded`, `OnDesync(tick)` to `match-flow`.
- `NetworkManager` (`StartAsHost`, `StartAsClient`, `StartAsRelayHost`, `StartAsRelayClient`, `JoinCode`, `Shutdown`) to `lobby-ui`: a newer start or shutdown stales an in-flight Relay setup, which returns false and builds nothing.
- `InputSerializer` handshake with `BuildIdentity` and `Compare`, and `LocalBuildIdentity.Current`, to `lobby-ui` and `backend-client`: a mismatched identity refuses the connection.
- `SetupAgreement` and `DraftSerializer` packets to `draft`: draft packets are accepted only after both peers agree the `MatchSetup`.
- `LocalBuildIdentity.SetupFor(mapId)` to `match-log`.
- `MatchConnection` (transport, slot, mode, loadout, ranked `matchId`, ordered `playerIds`) to `match-flow` and `lobby-ui`: survives scene loads until `Shutdown`; slot 0 is simulation player 0.

## Files
- `LockstepCore.cs`: delay, redundancy, speculation, holds, desync check, emotes; also `ILockstepTransport`.
- `InputSerializer.cs`: little-endian packets, `PacketType`, `TickInput`; identity schema is `Contracts/BuildIdentity.cs`.
- `ITickDriver.cs`, `LocalTickDriver.cs`; provider contract is `Contracts/ITickProvider.cs`.
- `DraftSerializer.cs`: setup, ready, loadout and placement packets.
- `SetupAgreement.cs`: host/guest map and rules agreement.
- `Unity/NetworkManager.cs`: DirectUDP and Unity Relay (DTLS), draft delivery acknowledgement.
- `Unity/LocalBuildIdentity.cs`, `Unity/LocalBuildIdentitySource.cs`: build identity and its injected provider.
- `Unity/MatchConnection.cs`: cross-scene launch data.
- `Unity/NetworkManagerTransport.cs`: internal transport/log adapters. `InputDelayController.cs` and `AttemptGate.cs` stay pure.

## Invariants
- Apply all P0 commands before P1; never trust ownership claimed on the wire.
- At most 64 commands per player per tick; reject implausible tick numbers; DirectUDP reads only the connected endpoint.
- Never record, hash or settle speculative state. A rewound span is always replayed from the confirmed copy, keeping local orders.
- Every input resends preceding inputs, and the whole unacknowledged span resends independently of new input; holds keep heartbeats alive.
- Input delay adapts within two to six ticks; disturbed periods do not train it.
- Speculation is bounded (twenty ticks); exhaustion or a speculative game over restores and holds.
- Emotes are cosmetic: outside the tick stream, sent twice, deduplicated by sequence.
- Wire or setup semantic changes bump `ProtocolVersion` and update serializers, handshake and tests together.

## Status
- Done: lockstep, setup agreement, Relay and LAN, emotes; foundation contracts and tick drivers; pure `NodeWar.Net` plus `NodeWar.Net.Unity` with Unity adapters under `Game/Network/Unity/`. `NetworkManager` requires `INetworkServices` through `UseServices`.
- Done: Lobby injects network services; Session alone accesses internal Unity transport/log adapters.
- Expected: wave 3 bumps the protocol for grid commands.

## Pressure points
- Inputs are unsigned; checkpoint packets omit the checkpoint tick.
- Two seats are built into ordering, packets and the core.
- Speculative cues can play before correction; draft disconnects are handled apart from match holds.

## Tests
`NodeWar.Network.Tests` runs two cores over a lossy in-memory link against a perfect-link reference, with rollback; `SweepTests` run only on request. Serializer and setup tests sit in `NodeWar.Lobby.Tests`. Use compile-check for Unity files. Relay, device backgrounding, scene wiring and feel need manual two-player runs.
