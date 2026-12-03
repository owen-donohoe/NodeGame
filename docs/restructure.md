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

What each stream may do:
- Edit only the paths it owns.
- When it moves a file, update the lines in any `dotnet/*.csproj` that link that
  file. Those lines are the only edits it may make outside its owned paths.
- Implement and consume the frozen interfaces assigned to it.
- Create the asmdefs for the assemblies it owns, once their edges are clean.
- Run the quality pass from `docs/roles/engineer.md` on the files it owns.
- Set the Status of the cards it owns to what is now true.

| Stream | Branch | Delivers |
|---|---|---|
| A Net | `refactor/modules-net` | `NodeWar.Net` (pure) and `NodeWar.Net.Unity`; `NetworkManager` uses R; `LocalBuildIdentitySource` provides I |
| B Input and View | `refactor/modules-input-view` | View implements P, C and W. Input consumes P, C, N and S. View and Water consume S. `NodeWar.Input`, `NodeWar.View.Water` and `NodeWar.View` asmdefs. `Selection/` and `Worldspace/` move under View. |
| C Lobby, Backend, UI art | `refactor/modules-lobby-backend` | `PlayerProfile` provides S and L; the Backend adapters provide R and use I and L. Lobby composition wires them. `NodeWar.Backend`, its Editor assembly, and the UIArt contents. |
| D Session and match UI | `refactor/modules-session` | `NodePanelManager` implements N; `DraftManager` implements D; `DebugPlayerSwitch` provides V. Session wires every stream's interfaces. `MatchPresentationData` replaces the UI's Backend reads. `GameManager` keeps its class, file and serialized fields. |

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
2. Move bots to `Game/Bots/` (`NodeWar.Bots`).
3. Add the `MatchUI`, `Session` and `DebugTools` asmdefs.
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
