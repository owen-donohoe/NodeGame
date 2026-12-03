# Restructure dependency inventory

Code is authoritative. Paths below are relative to `Assets/Scripts/`, except
`U/` = `Assets/UI/Scripts/`, `L/` = `Assets/Legacy/Lobby/`, `G/` = `Game/`.
Brace lists enumerate files, not directories; `.cs` is implicit in table file lists.
GameUI + Gameplay form MatchUI; LobbyUI + Lobby form Lobby. Assembly edges count
once per priority area; overlapping areas are not additive. F = foundation;
A/B/C/D = proposed streams below. These are proposals, not implemented contracts.

## Verified findings

| Priority / edge | Concrete uses: file — type/member — purpose | Resolution; ownership |
|---|---|---|
| 1 Input → Lobby | `G/Input/PointerGestureSource` — `PlayerProfile.Instance.Settings` — initial bindings | INTERFACE S below. B consumer; C profile; D Session wiring. |
| 1 View → Lobby | `G/View/BoardTerrainView`, `G/View/MovementPathRenderer` — `PlayerProfile.Instance.Settings.reducedMotion` — animation preference | INTERFACE S. B consumers; C provider; D wiring. |
| 1 Water → Lobby | `G/View/Water/{WaterQuality,WaterSurfaceView}` — profile settings — quality/battery saver and reduced motion | INTERFACE S; preserve live changes and default-before-profile behavior. B/C/D. |
| 1 MatchUI → Lobby | `U/Gameplay/MatchSettingsPanel` — `PlayerProfile.Settings/SetSettings` — load/save preferences | INTERFACE S. D consumer/wiring; C provider. Backend's profile reads are loadouts, covered in 8. |
| 2 Input → View | `G/Input/PointerGestureSource` — `VillagerView.GetVillagerID`, `NodeView.GetNodeID` — collider identity; `SelectionSystem` — `VillagerView.GetVillagerID`, `VillagerPositioner.transform.position` — legacy picking/lasso fallback; `CommandSystem` — `NodeView.TriggerHighlight` — order feedback; `HitFlashRouter` — `VillagerFlash.Flash` — touch feedback | INTERFACE P for picking/feedback; MOVE `HitFlashRouter` to View (already agreed). B both sides; D installs adapters. |
| 2 Input → Session | `G/Input/TapRouter` — `CameraController.RecentreOnHome/ToggleFitDefaultZoom` — camera gestures | INTERFACE C below. B consumer/implementation after camera move; D wiring. |
| 2 Input → MatchUI | `G/Input/TapRouter` — `NodePanelManager.OpenForNode/ClosePanel` — inspect/dismiss | INTERFACE N. Frozen `ISheetCloser` misses opening. F declares; B consumes; D implements/wires. |
| 2 View → MatchUI | `G/View/OutlineDriver.BindPanel` — `NodePanelManager.NodeInspected` — inspected-node outline | INTERFACE `INodeInspectionSource` in N (already frozen). B consumer; D implements/wires. |
| 3 Water → View | `G/View/Water/WaterSurfaceView` — parent `BoardTerrainView.ShoreReady` — defer shore upload; `TerrainPresentation.WaterSortingOrder` — layering; `WaterQuality.Apply` — `GraphicsTierRenderer.Apply` — pipeline quality | INTERFACE W for readiness. MOVE water sorting constant to Water (`WaterRenderOrder`); MOVE `GraphicsTierRenderer` to Water with `WaterQuality/WaterTierSettings`, its existing dependencies. B both sides; D/LobbyStage wire readiness. |
| 3 Lobby → View | `Lobby/Stage/LobbyStage` — `PlinthFactory`, `PlinthLayout.Height`, `PlayerColors.Neutral` — stage art; `U/LoadoutCatalog` — `DistrictFallback.Describe` — names; `U/WorkshopPage` — same — descriptions; `U/UIArtTheme` — `DistrictVisualTable` field — shared art | CHANGE allow Lobby → View: stage art reuse is intentional. MOVE theme's art dependency closure to UIArt before extraction (4). C consumers; B remaining world art. Lobby → Water and View → Water already allowed. |
| 4 MatchUI → Lobby | `U/Gameplay/{GameplayHUDController,MatchSettingsPanel}` — `UiRequired.Q/UiRequiredNames` — layout contracts; `{DraftScreenController,GameplayHUDController,NodeSheet}` — `SafeAreaBinder` — insets; `{EmotePanel,IndicatorLayer,MatchSettingsPanel,NodeSheet,NodeSheetContent,SheetResourceReadout}` — `LobbyIcon/Kind/Context` — glyphs; `MatchSettingsPanel` — `LobbyToggle`, `ControlsViewModel/ControlsRow` — settings controls; `{DraftPieceInfo,DraftScreenController,EquipContent,NodeSheet}` — `ItemTint` — item colour; `{ProgressDial,ResourceBar,ResourceRing}` — `UiArtMath.Geometry` — gauges; `{DraftScreenController,NodeSheet}` — `UIArt.Theme` — art; `{DraftPieceInfo,EquipContent,NodeSheet}` — `LoadoutTypes.LobbyIdForDistrict/LobbyIdForSuit` — IDs; `{DraftPieceInfo,DraftScreenController}` — `DistrictDefinition` — names/assets | MOVE shared helpers/art to UIArt; `ControlsViewModel` (all row types) to Settings; lobby-ID mapping members to Contracts `LoadoutIds`; `DistrictDefinition` to UIArt. Full closures/files under Foundation. F moves; C owns shared implementations; D consumers. |
| 4 Lobby → MatchUI | `U/StatHistogram` — `DistrictInfoFacts.Describe`, inferred `DistrictFact` values — district preview facts | MOVE `U/Gameplay/DistrictInfoFacts.cs` (including `DistrictFact`) to View: it already reads Simulation and `DistrictFallback`, and both UIs may reference View after 3. F move; B implementation; C/D consumers. `LobbyIconContext.NodeSheet` is an enum member, not a `NodeSheet` class dependency. |
| 5 MatchUI → Session | `G/UI/{DraftUI,DraftPlacementController}`, `U/Gameplay/DraftScreenController` — `DraftManager` interactions — placement/turns; `{DraftUI,DraftScreenController}` — `IDraftPresenter` — presentation; `GameplayHUDController` — `ICountdownPresenter` — countdown; `G/UI/DraftPlacementController`, `G/UI/Selection/LassoArmedCue`, `G/UI/Panel/NodePanelManager`, `U/Gameplay/{DraftScreenController,GameplayHUDController,IndicatorLayer}` — `CameraController` projection/zoom/focus — framing; `U/Gameplay/EmotePanel` — `EmoteRateLimiter.TryAccept/NextAllowedTime` — throttling; `GameplayHUDController` — `FrameRateCap.Apply` — display cap | MOVE camera + `BoardFraming` to View, limiter and presenter interfaces to MatchUI; INTERFACE D replaces presenter/placement references to concrete `DraftManager`. MOVE frame cap to UIArt. F moves/declarations; B camera; D remaining uses/implementation/wiring. `GameManager` occurrences in Gameplay are comments, not dependencies. |
| 5 MatchUI → DebugTools | `G/UI/Panel/{HUDManager,NodePanelManager}`, `U/Gameplay/GameplayHUDController` — `DebugPlayerSwitch.GetCurrentPlayerID` — displayed/command owner | INTERFACE V replaces concrete parameter/fields. F declaration; D both sides and wiring. |
| 5 Session → DebugTools | `G/Core/GameManager` — `DebugPlayerSwitch` creation/configuration/events and `PlaytestDebugMath.Allowed/TrySuddenDeathInFiveSeconds` — playtest control | MOVE `DebugPlayerSwitch`, `PlaytestDebugMath` to Session; the switch implements V. They are runtime Session collaborators, unlike independent debug tools. F moves; D implements/wires. Avoids Session ↔ DebugTools cycle. |
| 5 Lobby → Session | `U/LobbyUIController` — `FrameRateCap.Apply` — display cap | MOVE frame cap to UIArt with Settings reference; F move, C caller. `MatchLauncher`'s Core using is unused. |
| 6 Net → Backend | `G/Network/NetworkManager` — `GameServices.EnsureReadyAsync`, `BackendServices.SimulatedOffline` — relay authentication/drop simulation | MOVE `NetworkManager` to Net.Unity; INTERFACE R removes Backend even there. A consumer; C adapter; C launchers and D Session wire. |
| 6 Net → Backend.Shared | `G/Network/DraftSerializer` — `DistrictMigration.SourceType` — reject retired IDs; `LoadoutCapacityPolicy.IsHighShape` — packet dimensions | MOVE source-ID parsing to Contracts `LoadoutIds`; extract shape/default/lock policy as 7. No saved-data migration on wire. F extracts; A consumer; C delegates migration parsing. |
| 6 Net → Config | `G/Network/LocalBuildIdentity` — `GameBalance.LoadShared/Data/SharedResourceName` — content identity | MOVE to Net.Unity with `NetworkManagerTransport`/`UnityLockstepLog`; A. `LocalTickDriver` remains pure Net. |
| 7 Contracts → Backend.Shared | `Contracts/LoadoutData.Normalized` — `LoadoutCapacityPolicy.DefaultSuits/DefaultDistricts/LockedSuits/LockedDistricts` — defaults/locks | MOVE those members, capacities, shape checks and `DefaultLock/defaults/Defaults` into Contracts `LoadoutShapePolicy`. Keep inventory availability (`IsBaseUsable/IsVariantUsable`, ContentTable/SuitTree) in Backend.Shared, forwarding old policy entry points. F extraction; C forwarding. Avoid moving progression wholesale. |
| 8 Backend → Lobby | `Backend/BackendServices.Profiles` — profile `Loadout.suitIDs/districtIDs` delegates — fake profile equipment | INTERFACE L below. C both sides; Lobby composition supplies it before first fake-profile construction. |
| 8 Backend → Net | `Backend/UgsRankedQueueService.EnqueueAsync` — `LocalBuildIdentity.Current` — matchmaking build attributes | INTERFACE I below. C consumer; A provider; C Lobby wires, D Session configures its backend entry. No actual Backend/Backend.Shared → MatchLog: logs are byte arrays and `MatchResult` is Backend's own DTO. |
| 9 Lobby ↔ Legacy | `Lobby/LobbyManager` — `LobbyPanel/HomepagePanel/NetworkingModal` — serialized screens; `L/Panels/{LobbyPanel,GamemodePanel,ShopPanel,ProfilePanel,HomepagePanel,GroupSelectionPanel}` — `LobbyManager`/panel navigation; `{HomepagePanel,ProfilePanel,RenameModal,GroupSelectionPanel,NetworkingModal}` — `PlayerProfile` — profile/loadout; `HomepagePanel` — `TrophyBarLogic`; `GroupSelectionPanel` — suit/district definitions, `UnlockStates`; `NetworkingModal` — `LoadoutTypes` — equipment | MOVE assembly membership: fold all `Assets/Legacy/Lobby/**` into Lobby using `NodeWar.Lobby.asmref`, preserving script identities. F membership; C implementations. `NetworkingModal`'s Net serializers/packets/build/connection, its and `GroupSelectionPanel`'s BackendServices, and Contracts loadouts/mode then follow Lobby's revised row. Other legacy UI leaf files remain inside this membership. |
| Other: MatchUI → Backend | `U/Gameplay/ResourceVisibility.LocalArena` — `BackendServices.LastKnownState` — local arena | MOVE backend-dependent arena lookup into new Session `MatchPresentationData`; Session supplies `ResourceVisibility.SetLocalArena(int arena)`. D owns both sides; preserve backend refresh behavior. |
| Other: MatchUI → Backend.Shared | `ResourceVisibility.LocalArena` — `PlayerState.Rank.Arena` — resource visibility; `U/Gameplay/GameplayHUDController.ShowHold` — `HoldStatus.Title/Line/Action`; `ShowRankedResult` — `RankedResultStatus.Headline/Detail/Phase/Result.rrDelta`, `RankedResultPhase.Settled` — end-card presentation | MOVE backend DTO projection to Session `MatchPresentationData`; UI accepts `ShowHold(string title, string line, string action)` and `ShowRankedResult(string headline, string detail, bool gain)`. D both sides; C DTOs unchanged. |

## Additional graph omissions

| Edge | Verified use | Resolution / owner |
|---|---|---|
| Lobby → Simulation | `Lobby/Data/{LoadoutMatchSetup,LoadoutTypes}` — suit/district enums, roster, era count — setup; `Lobby/Stage/{LobbyStage,LobbyWaterGrid}` — terrain — water grid; `U/{LoadoutCatalog,LoadoutInfoModel,StatHistogram,WorkshopPage}` — district/suit types, `SuitStats`, `GameBalanceData` — previews | CHANGE allow explicit reference; harmless read-only model vocabulary. C. |
| Lobby → Net | `Lobby/LobbyManager` — `MatchConnection` (Net.Unity, already allowed); `U/{MatchLauncher,MatchLauncherPrivateLobby}` and `L/Panels/NetworkingModal` — `InputSerializer/PacketType/HandshakeVerdict` — handshake/private packets | CHANGE allow Net explicitly; Net.Unity references do not grant C# transitive references. C. |
| Lobby → Config | `U/WorkshopPage.TreeBalance` — `GameBalance.LoadShared/Data` — previews | CHANGE allow Config; read-only authoring data. C. |
| Lobby → Input | `U/LongPressManipulator` — `GestureThresholds.TapSlopPx` — common physical slop | CHANGE allow Input; avoids duplicating input thresholds or moving their classifier/metrics closure into UIArt. C. |
| MatchUI → Settings | `U/Gameplay/{GameplayHUDController,MatchSettingsPanel}` — `GameSettingsData`, bindings — preferences | CHANGE allow Settings, the intended shared pure schema. D. |
| Net.Unity → Simulation | moved `LocalBuildIdentity` — `SimulationVersion/BalanceHasher/GameBalanceData`; `MatchConnection`'s `LoadoutData` contains simulation-backed fields | CHANGE allow direct Simulation; identity implementation needs it. A. |
| UIArt → Simulation, Contracts, Settings (extraction consequences) | moved district art/table/fallback need enums/roster; moved `DistrictDefinition.category` uses `DistrictCategory`; moved frame cap uses `GameSettingsData` | CHANGE allow these leaf schemas; UIArt must never reference View. F/C. |
| View → View.Outline | `G/View/OutlineDriver` — `OutlineGroup/OutlineStyle` — silhouettes (existing nested asmdef) | CHANGE retain explicit Outline leaf row; B. Do not accidentally absorb it into View. |

False positives checked: Position/Order/Target/Phase/Route/Family/Settings and
other nested names do not establish edges. LobbyUI's apparent Legacy dependency
is also a false positive (`PrivateLobbyPanel`, plus a LobbyPage comment).
Settings types retain `NodeWar.Lobby`
namespaces in places; namespace spelling is not assembly membership. Net's Core
usings in `InputSerializer`/`LockstepCore` are stale. No real Simulation/Settings/
MatchLog outgoing violations found. `BalanceExport` is already under
`Backend/Editor/`; it needs an editor-only assembly referencing Backend, Config,
Simulation, not a runtime Backend → Config reference.

## Contract declarations to freeze

Signatures below are C# interface bodies. Unity types appear only in Unity
assemblies. Session means `GameManager`/future `MatchSession`; Lobby composition
means both `LobbyUIController` and legacy `LobbyManager` paths.

| ID / declaration assembly | Exact members | Implementation; consumers; wiring |
|---|---|---|
| S `IGameSettingsStore`, Settings | `GameSettingsData Settings { get; } void SetSettings(GameSettingsData settings);` | `PlayerProfile`; PointerGestureSource, BoardTerrainView, MovementPathRenderer, WaterQuality, WaterSurfaceView, MatchSettingsPanel; Session/Lobby composition. Static quality gets an explicit bound store; preserve defaults until profile exists and rebind across scenes. |
| P `IWorldPicking`, Input | `int VillagerId(UnityEngine.Collider collider); int NodeId(UnityEngine.Collider collider); bool TryGetNodePosition(int nodeID, out UnityEngine.Vector3 position);` | new View `WorldPicking`; PointerGestureSource/SelectionSystem; Session. Unresolved ID returns -1. |
| P `IOrderFeedback`, Input | `void HighlightNode(int nodeID, UnityEngine.Color tint);` | new View `OrderFeedback` wraps NodeView array; CommandSystem; Session. |
| C `ICameraGestures`, Input | `void RecentreOnHome(); void ToggleFitDefaultZoom();` | relocated CameraController; TapRouter; Session. |
| N `INodeInspector : ISheetCloser`, Input | `void OpenForNode(int nodeID);` inherited: `void ClosePanel();` | NodePanelManager; TapRouter; Session. ISheetCloser has only ClosePanel. `INodeInspectionSource` has `event System.Action<int> NodeInspected;`; NodePanelManager implements, OutlineDriver consumes; Session wires. These frozen seams are still absent from this code snapshot. |
| W `IShoreReadiness`, Water | `bool ShoreReady { get; }` | BoardTerrainView; WaterSurfaceView; BoardTerrainView supplies itself during creation; LobbyStage supplies always-ready implementation for standalone water. Remove concrete parent lookup. |
| D `IDraftInteraction`, MatchUI | `bool IsLocalPlayerTurn(); void SetHighlightedPick(int slotIndex); void ConfirmLocalPlacement(int slotIndex, int gridX, int gridZ); UnityEngine.Vector3 GridToWorld(int gridX, int gridZ); bool WorldToGrid(UnityEngine.Vector3 worldPos, out int gridX, out int gridZ);` | DraftManager; DraftUI, DraftPlacementController, DraftScreenController; Session. |
| D relocated `IDraftPresenter`, MatchUI | `void Initialize(IDraftInteraction manager, int localPlayerID); void ShowWaiting(bool waiting); void ShowInitialReveal(NodeWar.Simulation.BoardConfigData.InitialDistrictPlacement[] placements); void SweepIn(NodeWar.Simulation.DraftState state, int localPlayerID); void SweepOut(); void UpdateTimer(float remaining, float total); void OnTurnChanged(NodeWar.Simulation.DraftState state, int localPlayerID); void OnPlacementConfirmed(NodeWar.Simulation.DraftPlacement placement); System.Collections.Generic.List<UnityEngine.GameObject> GetPersistentPlacements(); bool TryGetPendingPlacement(out int slotIndex, out int gridX, out int gridZ);` | DraftUI/DraftScreenController implement; DraftManager and Session consume; Session wires. Relocated ICountdownPresenter: `void PlayCountdown(System.Action onComplete);` implemented by CountdownUI/GameplayHUDController, consumed by MatchTransitionController; Session wires. |
| V `IControlledPlayerSource`, Contracts | `int GetCurrentPlayerID();` | relocated DebugPlayerSwitch; HUDManager, NodePanelManager, GameplayHUDController; Session. Existing switch event stays Session-internal wiring. |
| R `INetworkServices`, Contracts | `System.Threading.Tasks.Task EnsureReadyAsync(); void SetSimulatedOffline(bool offline);` | new Backend `NetworkServicesAdapter` delegates GameServices/BackendServices; NetworkManager; Lobby composition/Session before relay start. |
| L `ILocalLoadoutSource`, Contracts | `LoadoutData Loadout { get; }` | PlayerProfile; BackendServices fake-profile delegates; Lobby composition. |
| I `IBuildIdentitySource`, Contracts | `BuildIdentity Current { get; }` | new Net.Unity `LocalBuildIdentitySource` wraps static LocalBuildIdentity; UgsRankedQueueService; Lobby composition/Session inject through BackendServices service construction. |

## Foundation additions

F must land these before branching; destinations become their stream's files.
No stream edits source and destination independently.

- Declare S at `Settings/IGameSettingsStore.cs`; P/C/N at
  `G/Input/{IWorldPicking,IOrderFeedback,ICameraGestures,INodeInspector,ISheetCloser,INodeInspectionSource}.cs`;
  W at `G/View/Water/IShoreReadiness.cs`; D at `G/UI/IDraftInteraction.cs`;
  V/R/L/I at `Contracts/{IControlledPlayerSource,INetworkServices,ILocalLoadoutSource,IBuildIdentitySource}.cs`.
- Extract policy into `Contracts/LoadoutShapePolicy.cs` from
  `Backend/Shared/LoadoutCapacityPolicy.cs`; rebind `Contracts/LoadoutData.cs`.
  Move `Backend/Shared/{CatalogKeys,CatalogIds}.cs` to Contracts; extract
  `DistrictMigration.SourceType` and `LoadoutTypes.LobbyIdForSuit/LobbyIdForDistrict`
  into `Contracts/LoadoutIds.cs`, leaving forwarding methods in
  `Backend/Shared/DistrictMigration.cs` and `Lobby/Data/LoadoutTypes.cs`.
- Move `G/Core/{CameraController,BoardFraming}.cs` to `G/View/`;
  `G/Core/{IDraftPresenter,ICountdownPresenter,EmoteRateLimiter}.cs` to `G/UI/`;
  `G/Debug/{DebugPlayerSwitch,PlaytestDebugMath}.cs` to `G/Core/`;
  `U/Gameplay/DistrictInfoFacts.cs` to `G/View/`.
- Move `U/ControlsViewModel.cs` to `Settings/`; move
  `U/{UiRequired,UiRequiredNames,SafeAreaBinder,LobbyIcon,LobbyIconKind,LobbyIconContext,LobbyIconUsage,LobbyToggle,LobbyToggleMath,LobbyMotion,InkPen,PaperMath,ItemTint,UiArtMath,UIArtLookup,UIArtTheme}.cs`
  to `U/Art/`; move `Lobby/Data/DistrictDefinition.cs` there;
  move `G/Core/FrameRateCap.cs` there. Move art closure
  `G/View/{DistrictVisual,DistrictVisualTable,DistrictFallback,BoardArtRules}.cs`
  there too. `PaperPoint` moves with PaperMath; make InkPen accessible to
  remaining Lobby painters. Preserve namespaces/serialized identities.
- Create `U/Art/NodeWar.UIArt.asmdef` now, including revised references:
  B must not wait for C to create it. Add
  `Assets/Legacy/Lobby/NodeWar.Lobby.asmref` with Lobby asmdef creation coordinated
  in foundation (rather than leaving Legacy in Assembly-CSharp).
- F updates linked `dotnet/*.csproj` entries and all affected namespace references
  for these moves, then freezes them. `InputBuffer/ICommandSink` remain in
  Simulation; correct the contradictory Contracts statements in restructure docs.
  MonoBehaviour/asset moves and accompanying metadata require connected-editor
  work under project rules; this inventory changes no assets.

## Stream split

All paths below are post-foundation. Prefix exclusions make ownership disjoint.
Contracts, project-link coordination and foundational asmdefs remain F-owned.

| Stream | Owned paths | Resolves |
|---|---|---|
| A Net | `G/Network/**`, `dotnet/NodeWar.Network.Tests/**`, `docs/systems/netcode.md` | 6; identity provider I; Net.Unity → Simulation. Move Unity adapters within this root. |
| B Input/View | `G/Input/**`, `G/View/**`, `G/UI/Selection/**`, `G/UI/Worldspace/**`, `dotnet/NodeWar.View.Tests/**`, `docs/systems/{input,world-view}.md` | 1–3 lower consumers/adapters; relocated camera/facts; Outline row. Move UI selection/worldspace under View before MatchUI asmdef. |
| C Lobby/Backend/shared presentation | `Lobby/**`, `Backend/**`, `Assets/Legacy/Lobby/**`, `U/*.cs` (top-level only), `U/Art/**`, `Settings/ControlsViewModel.cs`, `dotnet/NodeWar.Lobby.Tests/**`, `docs/systems/{lobby-ui,backend-client,ui-art,progression}.md` | 1 providers, 3 Lobby art, 4 shared widgets, 5 Lobby cap, 8–9, R/L/I service adapters/construction, Lobby graph omissions. |
| D Session/MatchUI/Debug | `G/Core/**`, `G/UI/**` excluding Selection/Worldspace, `U/Gameplay/**`, `G/Debug/**`, `docs/systems/{match-flow,match-ui,draft,bots}.md` | 1–5 consumers/Session wiring; runtime Debug cycle; Backend UI projections/arena. |

Collision files without foundation: CameraController, BoardFraming,
IDraftPresenter, ICountdownPresenter, EmoteRateLimiter, FrameRateCap,
DebugPlayerSwitch, PlaytestDebugMath, DistrictInfoFacts, DistrictDefinition,
LoadoutTypes, DistrictMigration, LoadoutCapacityPolicy, LoadoutData, shared UIArt
closure, csproj links. F moves/extracts once; subsequent ownership above is sole.
Session wiring edits only D's GameManager/MatchSession; C wires Lobby's roots.
Bots and final csproj globs remain orchestrator integration, as originally agreed.
Editor-only Backend assemblies belong C; creation must exclude Config references
from runtime Backend. No scene/prefab wiring is established by compilation.

## Revised allowed references

Names omit `NodeWar.`; pure flags/folders remain as map, except Legacy joins Lobby
and the named moves above. Only CHANGE recommendations add edges.

| Assembly | May reference |
|---|---|
| Simulation | nothing |
| Contracts | Simulation |
| Settings | nothing |
| Config | Simulation |
| MatchLog | Simulation |
| Net | Simulation, Contracts |
| Net.Unity | Net, Contracts, Config, Settings, **Simulation** |
| Backend.Shared | Contracts, Simulation |
| Backend | Backend.Shared, Contracts, Simulation |
| Input | Simulation, Contracts, Settings |
| Bots | Simulation, Contracts |
| View.Water | Simulation, Settings |
| View.Outline | no project assemblies (existing URP/Core Unity pipeline references) |
| View | Simulation, Contracts, Settings, Config, Input, View.Water, UIArt, **View.Outline** |
| UIArt | **Simulation, Contracts, Settings** |
| MatchUI | Simulation, Contracts, Config, Input, View, UIArt, **Settings** |
| Lobby | Backend.Shared, Backend, Contracts, Settings, UIArt, View.Water, Net.Unity, **Simulation, Net, Config, Input, View** |
| Session | everything above |
| DebugTools | Session and below |

## Counts and open questions

Unique directed assembly-edge incidences by priority: **1: 4; 2: 4; 3: 2;
4: 2; 5: 4; 6: 3; 7: 1; 8: 2; 9: 2** (9 counts placement's reciprocal
Lobby/Legacy edges). Areas 1 and 4 share MatchUI → Lobby; 6 and 8 remain distinct
directions. Additional findings: MatchUI → Backend/Backend.Shared (2), and the
eight graph-omission rows above (UIArt row groups three schema edges).

Open questions for the orchestrator:

1. Approve `INodeInspector : ISheetCloser` with `OpenForNode(int nodeID)` to correct the frozen tap-routing contract?
2. Approve the revised reference table, particularly UIArt's three schema references and Lobby's art/input references?
3. Approve folding Legacy into Lobby and moving runtime player-switch helpers into Session before streams start?
4. Who performs the connected-editor moves and metadata preservation required by the expanded foundation?
