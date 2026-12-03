---
summary: The module restructure: target assemblies, allowed references, frozen contracts, wave 0 streams with owned files, and the escalation protocol.
---

# Module restructure

The district grid needs a codebase where an agent works on one module with fixed
inputs and outputs, and the compiler rejects a boundary crossing. This file is the
contract for that work. Module cards (`docs/systems/`) say what each module is;
this file says what is changing, who changes it, and what everyone may assume.

## Decisions

- Lockstep stays. The wire carries commands and state hashes, never state.
- The grid model is a new assembly, `NodeWar.Grid`, built beside today's
  `NodeWar.Simulation` and switched to at the end.
- Wave 0 splits today's code into assemblies with no behaviour change. The same
  tests pass with the same hash baseline.

## Target assemblies

The assembly table and the allowed references are in `docs/map.md` under
**Allowed references**. This file does not repeat them.

## Foundation (already on `refactor/modules` when the streams start)

- `NodeWar.Contracts` holds:
  - `ITickProvider`, `IEmoteChannel` and `EmoteType`;
  - `BuildIdentity` and `ProtocolVersion`;
  - `LoadoutData`;
  - `InputBuffer` and `ICommandSink`.
- `NodeWar.Settings` holds `GameSettingsData` and `InputBindings`.
- `NodeWar.Config` has its asmdef.
- `MatchConnection` lives in `Game/Network/Unity/` (namespace `NodeWar.Network`).
- Every frozen contract below exists and compiles. Every `using` line is fixed.

## Frozen contracts

Streams code against these exactly. Changing one is an escalation, never a local
decision.

```csharp
namespace NodeWar.Contracts
{
    public interface ICommandSink { void EnqueueCommand(GameCommand command); }
    public sealed class InputBuffer : ICommandSink { public GameCommand[] DrainCommands(); }
    public interface ITickProvider
    {
        float TickAlpha { get; }
        event Action<TickEventLog> TickSimulated;
    }
}

namespace NodeWar.Network
{
    public interface ITickDriver : NodeWar.Contracts.ITickProvider
    {
        void Advance(float time, float realTime, float deltaTime, float unscaledDeltaTime);
        void Unpause(float time, float realTime);
        event Action<int, GameCommand[]> CommandsApplied;   // confirmed ticks only
        event Action<int, int> HashComputed;
    }
    public sealed class LocalTickDriver : ITickDriver
    {
        public LocalTickDriver(SimulationState state, InputBuffer buffer, int ticksPerSecond, Action beforeEachTick);
    }
    public sealed class LockstepCore : ITickDriver, NodeWar.Contracts.IEmoteChannel
    {
        public void Initialize(SimulationState state, InputBuffer buffer, ILockstepTransport transport,
                               int playerID, int ticksPerSecond, float time, float realTime);
        // other public members unchanged in wave 0
    }
}

namespace NodeWar.Input
{
    public interface ISheetCloser { void ClosePanel(); }
    public interface INodeInspectionSource { event Action<int> NodeInspected; }
    // TapRouter.Initialize(PointerGestureSource, SelectionSystem, CommandSystem, ISheetCloser)
    // OutlineDriver.BindPanel(INodeInspectionSource)  (OutlineDriver is in View)
}
```

`NodePanelManager` implements `ISheetCloser` and `INodeInspectionSource`.
`HitFlashRouter` moves to `Game/View/`, keeping its signature.

## Wave 0 streams

Each stream runs on its own sub-branch of `refactor/modules`, in its own worktree.

What each stream may do:
- Edit only the paths it owns. Everything else is read-only.
- When it moves a file, update the lines in any `dotnet/*.csproj` that link that
  file. Those lines are the only edits it may make outside its owned paths.

Every stream also:
- runs the quality pass from `docs/roles/engineer.md` on the files it owns;
- sets its cards' **Status** to what is now true.

### A: Net (`refactor/modules-net`)
- **Owns:** `Game/Network/**`, `dotnet/NodeWar.Network.Tests/**`, and the
  `netcode` and `match-log` cards.
- **Delivers:**
  - Unity-only files are in `Game/Network/Unity/`;
  - the asmdefs `NodeWar.Net` (pure) and `NodeWar.Net.Unity`;
  - Net references nothing outside its row in the assembly table.
- **Assumes:** the foundation; the frozen contracts.

### B: Input and world view (`refactor/modules-input-view`)
- **Owns:** `Game/Input/**`, `Game/View/**`, `Game/UI/Selection/**`,
  `Game/UI/Worldspace/**`, `dotnet/NodeWar.View.Tests/**`, and the `input` and
  `world-view` cards.
- **Delivers:**
  - `HitFlashRouter` is in View;
  - `Selection/` and `Worldspace/` are folded into `Game/View/` where View code
    needs them;
  - the asmdefs `NodeWar.Input`, `NodeWar.View.Water` and `NodeWar.View`.
- **Does not move:** `BotPlayer` and `BotSuitChoice`. They stay where they are
  (integration moves them).
- **Assumes:** the foundation; `NodeWar.UIArt` exists only after stream C. If View
  needs UIArt types before then, escalate.

### C: Lobby and backend (`refactor/modules-lobby-backend`)
- **Owns:** `Lobby/**`, `Assets/UI/Scripts/*.cs` (top level only, not `Gameplay/`),
  `Backend/**`, `dotnet/NodeWar.Lobby.Tests/**`, and the `lobby-ui`,
  `backend-client`, `ui-art` and `progression` cards.
- **Delivers:**
  - Backend references neither Net nor Config: build identity is passed in, and
    `BalanceExport` moves to `Backend/Editor/`;
  - theme and icon types move to `Assets/UI/Scripts/Art/`;
  - the asmdefs `NodeWar.Backend` and `NodeWar.UIArt`.
- **Assumes:** the foundation; `NodeWar.View.Water`'s public types are unchanged.

### D: Session and match UI (`refactor/modules-session`)
- **Owns:** `Game/Core/**`, `Game/UI/**` (except B's two folders),
  `Assets/UI/Scripts/Gameplay/**`, `Game/Debug/**`, and the `match-flow`,
  `match-ui`, `draft` and `bots` cards.
- **Delivers:**
  - `MatchSession`, a plain C# composition root. `GameManager` keeps its class name,
    file and serialized fields, and delegates to it.
  - Game UI (`Game/UI/`, `Assets/UI/Scripts/Gameplay/`) references no `Core` or
    `Debug` types.
- **Assumes:** the foundation; the frozen contracts.

## Escalation protocol

1. A stream that needs any of the following stops and ends its turn with a report
   starting `BLOCKED:`:
   - a path it does not own;
   - a change to a frozen contract;
   - a fact this file and its cards do not give.

   The report says: what it needs, why, and the smallest change it proposes.
2. The orchestrator decides. A missed fact is answered. A real contract change is
   made by the orchestrator on `refactor/modules`, then every stream it affects is
   told to merge `refactor/modules`.
3. Streams never coordinate with each other directly.

## Integration (orchestrator)

1. Merge the streams in the order A, B, C, D, running the full test suite after each.
2. Move bots to `Game/Bots/` (`NodeWar.Bots`).
3. Add the remaining asmdefs (`MatchUI`, `Lobby`, `Session`, `DebugTools`).
4. Switch `dotnet/` csprojs to folder globs.
5. Re-stamp the cards and update `docs/map.md`.

## After wave 0

| Wave | Work |
|---|---|
| 1 | `NodeWar.Grid`: tiles, map format, footprints, neighbour graph, link routes; seat-count agnostic; configuration is an instance, never a static |
| 2 | Map builder on the map format |
| 3 | Units, capacity and combat; grid `GameCommand` carries destinations, never paths; protocol bump; new log chunk |
| 4 | Intent sources (desktop, touch), resolver and `IWorldPicker`; tile view reads a read-only state by ID |
| 5 | Grid bot and rig |
| 6 | Cutover: Session and referee on Grid; the node model and villager views are deleted |
