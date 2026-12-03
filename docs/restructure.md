---
summary: The module restructure: decisions, foundation, frozen contracts, wave 0 streams with owned paths, the escalation protocol and the gates.
---

# Module restructure

The district grid needs a codebase where an agent works on one module with fixed
inputs and outputs, and the compiler rejects any boundary crossing.

How the restructure docs divide the work:
- This file is the contract: what is changing, who changes it, and what everyone may
  assume.
- `docs/restructure-inventory.md` is its detail: every verified cross-module use,
  the exact interface signatures, and the foundation's file list. Both files are
  retired when wave 0 merges.
- Module cards (`docs/systems/`) say what each module is.
- `docs/map.md` holds the assembly table and the allowed references.

## Decisions

- Lockstep stays. The wire carries commands and state hashes, never state.
- The grid model is a new assembly, `NodeWar.Grid`, built beside
  `NodeWar.Simulation` and switched to at the end.
- Wave 0 splits today's code into assemblies with no behaviour change. The same
  tests pass with the same hash baseline.
- The resolutions in the inventory are adopted as written, including:
  - **`INodeInspector : ISheetCloser`** adds `OpenForNode(int)`, because tap routing
    both opens and closes the sheet.
  - **The revised references in `docs/map.md`.** Lobby is a top-level presentation
    root and may reuse world-view art. UIArt may read the Simulation, Contracts and
    Settings schemas, but never View.
  - **Legacy joins Lobby** through `Assets/Legacy/Lobby/NodeWar.Lobby.asmref`.
  - **`DebugPlayerSwitch` and `PlaytestDebugMath` move to Session.** They are runtime
    collaborators, not debug tools.
  - **`InputBuffer` and `ICommandSink` stay in `NodeWar.Simulation`**
    (`Game/Simulation/`).
- **Moves need no Editor.** Unity tracks scripts by the GUID in their `.meta` file,
  not by assembly or path. Move a `.cs` file together with its `.meta` using
  `git mv`; never edit a `.meta` file. Unity generates `.meta` files for new files on
  its next import.

## Gates (every step, every stream)

- `powershell -File scripts/compile-check.ps1`. It compiles every asmdef from its
  current sources with only its declared references, so it fails on an undeclared
  edge.
- `dotnet test dotnet/NodeWar.sln`. The baseline is 4,919 passing tests. That count
  may only change when tests are added, and the hash baseline must not change.
- Scene and prefab wiring is checked later, in a connected Editor. Report it as not
  checked.

## Foundation (one engineer, before the streams)

The foundation starts from `refactor/modules-foundation`, which already has:
- `NodeWar.Contracts`, `NodeWar.Settings` and `NodeWar.Config`;
- `LocalTickDriver` and `ITickDriver`;
- `MatchConnection` in Net.

It lands the inventory's source changes, with assembly deferrals below:
- declares every interface in the inventory's contract table, in the file it names;
- extracts `LoadoutShapePolicy` and `LoadoutIds`;
- moves the camera, presenters, debug switch, district facts and the shared UI art
  closure;
- defers the `NodeWar.UIArt` asmdef: the moved art sources still use Lobby's
  `LobbyPageID` in `LobbyMotion.PillIndex/ContentDirection`;
- defers the Lobby asmdef and Legacy asmref: Backend, Net/Net.Unity, Input, View
  and Water collaborators still compile in Assembly-CSharp;
- isolates `Config/Editor/BoardConfigMigration.cs` under the Editor-only
  `NodeWar.Config.Editor` asmdef without moving the source;
- deletes `TickRunner`;
- fixes `dotnet/*.csproj` links;
- leaves every asmdef that exists passing the compile check.

What the foundation does not do: it implements no interface beyond what existing
classes already satisfy, and it rewires no consumer. Those jobs belong to the
streams.

## Frozen contracts

These are what the streams code against. Changing one is an escalation, never a
local decision.

```csharp
namespace NodeWar.Simulation
{
    public interface ICommandSink { void EnqueueCommand(GameCommand command); }
    public sealed class InputBuffer : ICommandSink { public GameCommand[] DrainCommands(); }
}
namespace NodeWar.Contracts
{
    public interface ITickProvider { float TickAlpha { get; } event Action<TickEventLog> TickSimulated; }
}
namespace NodeWar.Network
{
    public interface ITickDriver : ITickProvider
    {
        void Advance(float time, float realTime, float deltaTime, float unscaledDeltaTime);
        void Unpause(float time, float realTime);
        event Action<int, GameCommand[]> CommandsApplied;   // confirmed ticks only
        event Action<int, int> HashComputed;                // confirmed ticks only
    }
    public sealed class LocalTickDriver : ITickDriver
    {
        public LocalTickDriver(SimulationState state, InputBuffer buffer, int ticksPerSecond, Action beforeEachTick);
    }
    // LockstepCore : ITickDriver, IEmoteChannel. Other public members unchanged.
}
```

Also frozen: every interface in the inventory's **Contract declarations to freeze**
table. That is S, P, C, N (including `ISheetCloser` and `INodeInspectionSource`), W,
D (`IDraftInteraction` and the relocated `IDraftPresenter` and
`ICountdownPresenter`), V, R, L and I, with the members, declaring assembly,
implementer, consumers and wiring exactly as listed there.

## Wave 0 streams

Owned paths are in the inventory's **Stream split** table, and they are disjoint.

Already true on `refactor/modules` when the streams start (the seams):
- `PlayerProfile` implements S and L.
- `NodePanelManager` implements N and `INodeInspectionSource`.
- `DebugPlayerSwitch` implements V.
- `DraftManager` implements D.
- `BoardTerrainView` implements W.
- `CameraController` implements C.
- `LocalBuildIdentitySource` (in `Game/Network/`) provides I.
- `NetworkManager.UseServices(INetworkServices)` is the injection point for R.
- `WaterSurfaceView.Initialize(IShoreReadiness shore, ...)` takes W as its first parameter. `BoardTerrainView` passes itself; `LobbyStage` passes `AlwaysShoreReady.Instance`.
- `WaterQuality.Bind(IGameSettingsStore store)` is the injection point for S into water. Stream B makes water read it; stream C calls it on the Lobby side; stream B calls it on the match side.

What each stream may do:
- Edit only the paths it owns. There are two exceptions:
  - **csproj links:** when it moves a file, it updates the lines in
    `dotnet/*.csproj` that link that file.
  - **Composition call sites:** in `Game/Core/GameManager.cs`,
    `Lobby/LobbyManager.cs`, `Assets/UI/Scripts/LobbyUIController.cs`,
    `Assets/UI/Scripts/MatchLauncher*.cs` and `Lobby/Stage/LobbyStage.cs`, it
    edits only the lines that construct, initialize or bind its own classes or
    adapters. No other edits, no reordering, no cleanup in those files.
- Implement and consume the frozen interfaces assigned to it.
- Create an asmdef only when every assembly it references already exists as an
  asmdef on `refactor/modules`. Otherwise it leaves the edges clean and integration
  creates the asmdef.
- Run the quality pass from `docs/roles/engineer.md` on the files it owns. The
  composition files are excluded until integration.
- Set the Status of the cards it owns to what is now true.

| Stream | Branch | Delivers |
|---|---|---|
| A Net | `refactor/modules-net` | Unity-only files moved to `Game/Network/Unity/` (including `LocalBuildIdentitySource`). `NetworkManager` uses R from `UseServices` and has no Backend reference. The `NodeWar.Net` (pure) and `NodeWar.Net.Unity` asmdefs. |
| B Input and View | `refactor/modules-input-view` | New View adapters implement P (`WorldPicking`, `OrderFeedback`). Input consumes P, C, N and S, and drops every View, Core and Lobby reference. View and Water consume S; Water uses W, and `GraphicsTierRenderer` moves into Water. `Selection/` and `Worldspace/` move under View. The `NodeWar.Input` and `NodeWar.View.Water` asmdefs; the View asmdef waits for UIArt. B wires its adapters at the `GameManager` call sites. |
| C Lobby, Backend, UI art | `refactor/modules-lobby-backend` | The R adapter in Backend, injected with `UseServices` at the Lobby call sites. `UgsRankedQueueService` uses I. `BackendServices` uses L. The Lobby water stage supplies an always-ready W. `LobbyMotion` no longer reaches `LobbyPageID`, so UIArt is clean. The `NodeWar.Backend`, Backend Editor and `NodeWar.UIArt` asmdefs. Lobby edges are clean; its asmdef waits for integration. |
| D Match UI | `refactor/modules-session` | Match UI uses N, D, V and the relocated presenters, and has no Core, Debug, Lobby or Backend reference. `MatchPresentationData` replaces the UI's Backend reads. `MatchSettingsPanel` uses S. D wires its own classes at the `GameManager` call sites. The `GameManager` to `MatchSession` extraction is an integration step. |

## Escalation protocol

1. A stream that needs any of the following stops and ends its turn with a report
   starting `BLOCKED:`:
   - a path it does not own;
   - a change to a frozen contract;
   - a fact that the contract, the inventory and its cards do not give.

   The report says: what it needs, why, and the smallest change it proposes.
2. The orchestrator decides. A missed fact is answered. A real contract change is
   made by the orchestrator on `refactor/modules`, and every stream it affects is
   told to merge `refactor/modules`.
3. Streams never coordinate with each other directly.

## Integration (orchestrator)

1. Merge the streams in the order A, B, C, D, running both gates after each.
2. Extract `MatchSession` from `GameManager` (one Sol engineer, after the streams merge). Move bots to `Game/Bots/` (`NodeWar.Bots`).
3. Add the remaining asmdefs: `View`, `Lobby` (and its Legacy asmref), `MatchUI`, `Session`, `DebugTools`.
4. Switch the `dotnet/` csprojs to folder globs.
5. Retire this file and the inventory, and update `docs/map.md` and the card
   Statuses.

## After wave 0

| Wave | Work |
|---|---|
| 1 | `NodeWar.Grid`: tiles, map format, footprints, neighbour graph, link routes. Seat-count agnostic; configuration is an instance, never a static. |
| 2 | Map builder on the map format |
| 3 | Units, capacity and combat. The grid `GameCommand` carries destinations, never paths. Protocol bump; new log chunk. |
| 4 | Intent sources (desktop, touch) and the resolver. The tile view reads a read-only state by ID. |
| 5 | Grid bot and rig |
| 6 | Cutover: Session and the referee run on Grid; the node model and villager views are deleted |
