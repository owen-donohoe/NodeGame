---
summary: Every Node War module, its assembly and allowed references, the three flows, versions, trust boundaries and the top pressure points.
sources:
  - docs/systems/
verified: 588b0db5
---

# Module map

Modules, assemblies, dependencies and data flows. Module cards
live in `docs/systems/`. **Planned waves** describes work; the Notion
Roadmap tracks progress.

## The shape

```
device input --> input (selection, gestures) --GameCommand--> InputBuffer
                                                                   |
           local: LocalTickDriver   or   networked: LockstepCore (netcode)
                     agree commands per tick, hash, speculate
                                                                   |
                       CommandProcessor + SimulateTick (simulation, economy)
                                                                   |
                         state + TickEventLog (read only) --> world-view, match-ui, match-log
backend-client <--> cloud (matchmaking, referee, settlement)
match-flow (Session) is the only code that knows every module.
```

Presentation never writes simulation state; every change is a command. The wire
carries commands and hashes, never state.

## Modules

| Card | Assembly (target) | Status | Role |
|---|---|---|---|
| `grid` | `NodeWar.Grid` | exists | Tile maps, placement and deterministic routing |
| `simulation` | `NodeWar.Simulation` | exists | Match state, tick loop and state hash |
| `economy` | `NodeWar.Simulation` | exists | Resources, production and district behaviours |
| `commands` | `NodeWar.Simulation` | exists | Command vocabulary, `InputBuffer`, `CommandProcessor`, eligibility |
| `board` | `NodeWar.Simulation`, `NodeWar.Config` | exists | Terrain, tick-0 setup, balance, hashing |
| `draft` | `NodeWar.Simulation`, `NodeWar.Session` | exists | Placement rules and turns |
| `match-flow` | `NodeWar.Session` | exists | Composition, lifecycle and ticking |
| `netcode` | `NodeWar.Net`, `NodeWar.Net.Unity` | exists | Lockstep, transport, setup and emotes |
| `input` | `NodeWar.Input` | exists | Gestures, selection, camera and commands |
| `world-view` | `NodeWar.View`, `NodeWar.View.Water`, `NodeWar.View.Grid` | exists | Boards, units, paths, outlines, water |
| `map-builder` | `NodeWar.MapEditing`, `NodeWar.MapBuilder` | exists | Terrain authoring and Editor launch |
| `match-ui` | `NodeWar.MatchUI` | exists | HUD, node sheet, draft screen, end card |
| `bots` | `NodeWar.Bots` | exists | Scripted opponent and balance rig |
| `match-log` | `NodeWar.MatchLog` | exists | Logs, replay, consistency |
| `backend-client` | `NodeWar.Backend`, `NodeWar.Backend.Shared` | exists | UGS ports, adapters and fakes |
| `cloud` | `dotnet/NodeWarCloud` | exists | Cloud Code, settlement, matchmaking; the referee runs `match-log` |
| `progression` | `dotnet/NodeWar.Progression`, `NodeWar.Backend.Shared` | exists | Rating, settlement rules, catalog, inventory policies |
| `lobby-ui` | `NodeWar.Lobby` | exists | Lobby pages, launch and account flows, local profile |
| `ui-art` | `NodeWar.UIArt` | exists | Theme, icons, art lookup |
| `tooling` | `dotnet/`, `scripts/`, CI | available | Test projects, guards, compile check, doc scripts |

Folders are under `Assets/Scripts/` unless they start with `Assets/`.

## Allowed references

`pure` assemblies have no UnityEngine and are compiled by `dotnet/` too.

| Assembly | Folder | Pure | May reference |
|---|---|---|---|
| `NodeWar.Grid` | `Game/Grid/` | yes | nothing |
| `NodeWar.MapEditing` | `Game/MapEditing/` | yes | Grid |
| `NodeWar.Simulation` | `Game/Simulation/` | yes | nothing |
| `NodeWar.Contracts` | `Contracts/` | yes | Simulation |
| `NodeWar.Settings` | `Settings/` | yes | nothing |
| `NodeWar.Config` | `Game/Config/` | no | Simulation |
| `NodeWar.MatchLog` | `MatchLog/` | yes | Simulation |
| `NodeWar.Net` | `Game/Network/` | yes | Simulation, Contracts |
| `NodeWar.Net.Unity` | `Game/Network/Unity/` | no | Net, Contracts, Config, Settings, Simulation |
| `NodeWar.Backend.Shared` | `Backend/Shared/` | yes | Contracts, Simulation |
| `NodeWar.Backend` | `Backend/` | no | Backend.Shared, Contracts, Simulation |
| `NodeWar.Input` | `Game/Input/` | no | Simulation, Contracts, Settings |
| `NodeWar.Bots` | `Game/Bots/` | yes | Simulation, Contracts |
| `NodeWar.View.Water` | `Game/View/Water/` | no | Simulation, Settings |
| `NodeWar.View.Grid` | `Game/View/Grid/` | no | Grid, View.Water, Simulation, Settings |
| `NodeWar.View.Outline` | `Game/View/Outline/` | no | nothing (Unity pipeline only) |
| `NodeWar.View` | `Game/View/` | no | Simulation, Contracts, Settings, Config, Input, View.Water, View.Outline, UIArt |
| `NodeWar.UIArt` | `Assets/UI/Scripts/Art/` | no | Simulation, Contracts, Settings (never View) |
| `NodeWar.MatchUI` | `Game/UI/`, `Assets/UI/Scripts/Gameplay/` | no | Simulation, Contracts, Config, Settings, Input, View, UIArt |
| `NodeWar.Lobby` | `Lobby/`, `Assets/UI/Scripts/`, `Assets/Legacy/Lobby/` (asmref) | no | Simulation, Contracts, Settings, Config, Input, View, View.Water, UIArt, Net, Net.Unity, Backend.Shared, Backend |
| `NodeWar.Session` | `Game/Core/` | no | everything above |
| `NodeWar.DebugTools` | `Game/Debug/` | no | Session and below |
| `NodeWar.MapBuilder` | `Game/MapBuilder/` | no | MapEditing, Grid, View.Grid, View.Water, Settings, UIArt |

Never allowed:
- View, MatchUI or Input reaching Net, Backend or Session.
- Net reaching Backend or Session.
- Simulation or Grid reaching anything.

Unity package/plugin references are omitted from the table. Presentation shares
unchanged vendor tween extensions through `DOTween.Modules`. Editor tools have
Editor-only assemblies; remaining predefined code can see auto-referenced assemblies.

## Flow 1: a match starts

1. `lobby-ui` freezes the local choices.
   - Ranked play uses `backend-client` queue and rendezvous, plus `cloud` allocation.
   - Private and local play stay unranked.
   - `MatchConnection` (`netcode`) carries slot order, match ID and loadout across
     the scene change.
2. `netcode` connects the peers and agrees the setup before any draft packet:
   map, board hash, simulation version and balance hash.
3. `draft` runs the placement turns, `match-ui` draws them, and the picks travel
   through `netcode`.
4. `board`'s `MatchFactory` builds the tick-0 `SimulationState`. Live matches, the
   referee and the rig all use the same factory.

## Flow 2: a tick

1. `input` and `bots` enqueue `GameCommand`s on the `InputBuffer`.
2. An `ITickDriver` applies them, then runs `SimulateTick`:
   - local play uses `LocalTickDriver`;
   - networked play uses `LockstepCore`, which stamps sender ownership and applies
     P0's commands before P1's.
3. `world-view` and `match-ui` read the state and the `TickEventLog`.
4. `netcode` exchanges confirmed hashes; a mismatch is a desync.
   - Speculation restores and replays.
   - Only confirmed ticks reach `CommandsApplied`, `HashComputed` and `match-log`.

## Flow 3: a match ends

1. A played win comes from `simulation`. A ranked surrender or disconnect is
   resolved by `cloud`.
2. The log is saved locally, and ranked matches upload it through
   `backend-client`.
3. `cloud` checks eligibility, then replays the log with the `match-log` referee
   over `board` and `simulation`.
   - Agreeing reports settle through `progression`.
   - Disagreement becomes a dispute.
   - A lone report can time out to void.
4. `backend-client` follows the result for the end card and the lobby refresh.

## Trust and build boundaries

- Pure assemblies compile into the peers, the tests, the rig and the referee.
  Deployed build, version and content still have to agree.
- Clients read only their own protected Cloud Save records; only `cloud` writes
  them. Match records, presence and uploaded logs are server-only.
- The referee proves the two logs are consistent, not who sent each command. A
  client can fabricate both players' commands until command signatures exist.
- Cosmetics travel to the opponent and into the log, but never into the
  simulation or the hash.
- Which UI tree runs (UI Toolkit or legacy uGUI) is set in the scene, not in code.

## Versions

| Version | Bump when | Owner |
|---|---|---|
| `SimulationVersion` | The same inputs give different results | `simulation` |
| Balance / content hash | Balance data changes | `board` |
| `ProtocolVersion` | Wire layout or setup semantics become incompatible | `netcode` (lives in Contracts) |
| Match log format and chunk tags | Framing breaks, or a payload changes | `match-log` |
| Catalog IDs | Never reused; retired instead | `progression` |
| Settings version | The device preference schema changes | `input` (lives in Settings) |

## Planned waves

The district-grid redesign. Cards name these waves under **Expected**; the Notion
Roadmap tracks progress.

| Wave | Work |
|---|---|
| 1 | `NodeWar.Grid` beside `NodeWar.Simulation`: tiles, map format, footprints, neighbour graph, link routes. Border tiles are doors; blocking types declare gates. N seats with teams; configuration is an instance, never a static. |
| 2 | 2a: shared 3D grid board view and builder terrain tools; 2b: districts, validation, save, admin publish, entry points |
| 3 | Units, capacity and combat, plus the `IMatchModel` interface. The grid `GameCommand` carries destinations, never paths. Team rules, per-seat commands, no overkill. Protocol bump; new log chunk; emotes logged as a cosmetic chunk. |
| 4 | Desktop and touch intent sources and resolver. Specify immediate, confirmed and refused feedback and tunables first. Use plain C# presenters, greybox art via UIArt and UI Toolkit. Sandbox live-edits `GridRules` crowding against the bot. |
| 5 | Grid bot and the balance rig |
| 6 | Cutover: Session and the referee run on Grid; the node model and villager views are deleted. The RL training environment follows. |
| Later | Log player (replay viewer), then live spectating by command chunks, then TV over a CDN, then 2v2 and free-for-all. |

## Top pressure points

- **Two-seat interfaces.** Signed claiming, two cores, P0-before-P1 order and
  pairwise settlement. `NodeWar.Grid` must be seat-count agnostic from the start.
- **Process-global configuration.** Simulation statics force sequential rig runs
  and a referee lock. Grid configuration is an instance.
- **Presentation reads live arrays.** Views must survive rollback. The grid view
  reads by ID.
- **Three UI trees coexist.** Every presentation change must know which one runs.
- **Bots cover only part of the action set**, which limits balance conclusions.
