---
system: netcode
summary: Exchanges tick commands and state hashes between two peers, agrees match setup, hides link disruption and carries emotes.
sources:
  - Assets/Scripts/Game/Network/
  - Assets/Scripts/Game/Core/MatchConnection.cs
  - dotnet/NodeWar.Network.Tests/
verified: 01aebc96
---

# Netcode

## Purpose
Deterministic lockstep between two peers: the wire carries commands and state hashes, never state. Without it there is no networked match, setup agreement or ranked connection.

## Owns
- `Assets/Scripts/Game/Network/` and `dotnet/NodeWar.Network.Tests/`. Assembly-CSharp until stream A; target `NodeWar.Net` (pure) and `NodeWar.Net.Unity`.
- `Core/MatchConnection`, until the foundation moves it into `Game/Network/Unity/`.

## Inputs
- `SimulationState`, `SimulateTick`, `SimulationStateHasher`, `SimulationState.CopyFrom` from `simulation`: state is already built; copy and hash cover every replicated field.
- `InputBuffer` of local `GameCommand`s from `commands`.
- `GameBalance` (content hash), `IBoardCatalog` and `SimulationVersion.Current` from `board` and `simulation`: identify what this build plays.
- `time`, `realTime`, delta times and `Unpause` from `match-flow`: monotonic seconds; the core reads no Unity clock.
- Start requests (LAN address or Relay join code) from `lobby-ui`.
- `LoadoutData` and draft placements from `draft` and `lobby-ui`: serialized for the peer.

## Outputs
- `LockstepCore` (`ITickProvider`, `IEmoteChannel`, `TickAlpha`) to `match-flow`: P0 commands apply before P1, with ownership stamped from the sender slot.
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
- `InputSerializer.cs`: little-endian packets, `PacketType`, `BuildIdentity`, `TickInput`.
- `DraftSerializer.cs`: setup, ready, loadout and placement packets.
- `SetupAgreement.cs`: host/guest map and rules agreement.
- `NetworkManager.cs`: DirectUDP and Unity Relay (DTLS) sockets, draft delivery acknowledgement.
- `LocalBuildIdentity.cs`: this build's protocol, sim version and balance hash.
- `Core/MatchConnection.cs`: cross-scene launch data.
- Internal: `NetworkManagerTransport.cs`, `InputDelayController.cs`, `AttemptGate.cs`.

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
- Done: lockstep with adaptive delay, redundancy, speculation and rollback, setup agreement, Relay and LAN, emotes.
- Expected: foundation moves `MatchConnection`, `ProtocolVersion`, the tick and emote interfaces and `InputBuffer` out of their current folders and adds `ITickDriver` with `LocalTickDriver`; stream A moves Unity-only files into `Game/Network/Unity/` and adds both asmdefs; wave 3 bumps the protocol for grid commands.

## Pressure points
- Inputs are unsigned; checkpoint packets omit the checkpoint tick.
- Two seats are built into ordering, packets and the core.
- Speculative cues can play before correction; draft disconnects are handled apart from match holds.

## Tests
`NodeWar.Network.Tests` runs two cores over a lossy in-memory link against a perfect-link reference, with rollback; `SweepTests` run only on request. Serializer and setup tests sit in `NodeWar.Lobby.Tests`. Use compile-check for Unity files. Relay, device backgrounding, scene wiring and feel need manual two-player runs.
