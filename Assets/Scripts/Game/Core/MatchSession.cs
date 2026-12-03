using UnityEngine;
using static UnityEngine.Object;
using NodeWar.Settings;
using UnityEngine.SceneManagement;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Input;
using NodeWar.Debugging;
using NodeWar.UI;
using NodeWar.Network;
using NodeWar.View.Outline;
using System.Collections.Generic;
using DG.Tweening;
using MatchPhase = NodeWar.Core.MatchStartupSequence.MatchPhase;
using NodeWar.Contracts;

namespace NodeWar.Core
{
    public sealed class MatchSession
    {
        private readonly GameBalance balance;
        private readonly BoardConfig boardConfig;

        private readonly GameObject nodePrefabDefault;
        private readonly GameObject nodePrefabCore;
        private readonly GameObject nodePrefabFarm;
        private readonly GameObject nodePrefabMine;
        private readonly GameObject nodePrefabVillage;
        private readonly GameObject nodePrefabBarracks;
        private readonly GameObject nodePrefabForge;
        private readonly GameObject nodePrefabCamp;
        private readonly GameObject nodePrefabShrine;
        private readonly GameObject nodePrefabArsenal;
        private readonly GameObject nodePrefabSanctuary;
        private readonly GameObject nodePrefabWatchtower;
        private readonly GameObject nodePrefabRampart;
        private readonly GameObject nodePrefabMarket;

        private readonly NodeWar.View.DistrictVisualTable districtVisuals;

        private readonly GameObject villagerPrefab;

        private readonly NodeWar.View.PathCurveSettings pathCurveSettings;

        private readonly NodeWar.View.OpponentRouteSettings opponentRouteSettings;

        private readonly NodeWar.View.IndicatorSettings indicatorSettings;

        private NodeWar.View.IndicatorDirector indicatorDirector;

        private readonly NodeWar.View.ScreenShakeSettings screenShakeSettings;
        private NodeWar.View.ScreenShakeDirector screenShake;

        // Look and player flags for the core breach bar and the breacher
        // highlight. Not serialized: the HUD writes the flags from the settings
        // card, and breachBarMax comes from the balance data.
        private readonly NodeWar.View.BreachCueSettings breachCues = new NodeWar.View.BreachCueSettings();

        private readonly GameObject uiManagerPrefab;
        private NodePanelManager nodePanelManager;
        private GameOverPanel gameOverPanel;

        private readonly bool useUIToolkitHUD;

        private readonly GameObject uiToolkitHudRoot;

        private GameplayHUDController uiToolkitHud;

        private readonly MatchTransitionController transitionController;

        private readonly GameObject draftUIPrefab;

        private readonly bool useUIToolkitDraft;

        private readonly GameObject uiToolkitDraftRoot;

        private readonly GameObject placementPreviewPrefab;
        private readonly GameObject gridCellMarkerPrefab;

        private readonly SimulationState state = new SimulationState();
        public SimulationState State => state;

        private DebugPlayerSwitch debugPlayerSwitch;
        private HUDManager hudManager;
        private CameraController cameraController;

        private Transform nodeParent;
        private Transform villagerParent;

        private InputBuffer inputBuffer;
        private ITickProvider tickProvider;
        private SelectionSystem selectionSystem;
        private CommandSystem commandSystem;

        // View references
        private NodeWar.View.VillagerPositioner[] villagerPositioners;
        private int trackedVillagerCount;
        private Transform[] villagerTransforms;

        // Outline groups, indexed in step with the view arrays beside them.
        private OutlineGroup[] villagerOutlines;
        private OutlineGroup[] nodeOutlines;
        private NodeWar.View.OutlineDriver outlineDriver;
        private NodeWar.View.NodePresentation[] nodePresentations;
        private NodeWar.View.NodeView[] nodeViews;
        private NodeWar.View.MovementPathRenderer pathRenderer;
        private NodeWar.View.PendingOrderView pendingOrderView;

        // Network
        private LocalTickDriver localDriver;
        private LockstepCore lockstep;
        // Kept so Update and LateUpdate can check for a destroyed manager.
        private NetworkManager lockstepNetwork;
        // GameBalanceData.ticksPerSecond is separate and not used here.
        private const int TicksPerSecond = 10;
        private NodeWar.Input.BotPlayer botPlayer;

        // Game over
        private bool gameOverHandled = false;

        // Draft
        private DraftManager draftManager;
        private NodeWar.View.BoardTerrainView terrainView;
        private DraftResult? pendingDraftResult;

        private MatchStartupSequence startup;
        private MatchPhase matchPhase => startup != null ? startup.Phase : MatchPhase.PreDraft;

        internal sealed class References
        {
            internal GameBalance balance;
            internal BoardConfig boardConfig;
            internal GameObject nodePrefabDefault;
            internal GameObject nodePrefabCore;
            internal GameObject nodePrefabFarm;
            internal GameObject nodePrefabMine;
            internal GameObject nodePrefabVillage;
            internal GameObject nodePrefabBarracks;
            internal GameObject nodePrefabForge;
            internal GameObject nodePrefabCamp;
            internal GameObject nodePrefabShrine;
            internal GameObject nodePrefabArsenal;
            internal GameObject nodePrefabSanctuary;
            internal GameObject nodePrefabWatchtower;
            internal GameObject nodePrefabRampart;
            internal GameObject nodePrefabMarket;
            internal NodeWar.View.DistrictVisualTable districtVisuals;
            internal GameObject villagerPrefab;
            internal NodeWar.View.PathCurveSettings pathCurveSettings;
            internal NodeWar.View.OpponentRouteSettings opponentRouteSettings;
            internal NodeWar.View.IndicatorSettings indicatorSettings;
            internal NodeWar.View.ScreenShakeSettings screenShakeSettings;
            internal GameObject uiManagerPrefab;
            internal bool useUIToolkitHUD;
            internal GameObject uiToolkitHudRoot;
            internal MatchTransitionController transitionController;
            internal GameObject draftUIPrefab;
            internal bool useUIToolkitDraft;
            internal GameObject uiToolkitDraftRoot;
            internal GameObject placementPreviewPrefab;
            internal GameObject gridCellMarkerPrefab;
        }

        private readonly MonoBehaviour owner;
        private readonly GameObject host;
        private readonly IGameSettingsStore settingsStore;
        private NodeWar.View.WorldPicking worldPicking;

        internal MatchSession(MonoBehaviour owner, References references)
        {
            this.owner = owner != null ? owner : throw new System.ArgumentNullException(nameof(owner));
            host = owner.gameObject;
            balance = references.balance;
            boardConfig = references.boardConfig;
            nodePrefabDefault = references.nodePrefabDefault;
            nodePrefabCore = references.nodePrefabCore;
            nodePrefabFarm = references.nodePrefabFarm;
            nodePrefabMine = references.nodePrefabMine;
            nodePrefabVillage = references.nodePrefabVillage;
            nodePrefabBarracks = references.nodePrefabBarracks;
            nodePrefabForge = references.nodePrefabForge;
            nodePrefabCamp = references.nodePrefabCamp;
            nodePrefabShrine = references.nodePrefabShrine;
            nodePrefabArsenal = references.nodePrefabArsenal;
            nodePrefabSanctuary = references.nodePrefabSanctuary;
            nodePrefabWatchtower = references.nodePrefabWatchtower;
            nodePrefabRampart = references.nodePrefabRampart;
            nodePrefabMarket = references.nodePrefabMarket;
            districtVisuals = references.districtVisuals;
            villagerPrefab = references.villagerPrefab;
            pathCurveSettings = references.pathCurveSettings;
            opponentRouteSettings = references.opponentRouteSettings;
            indicatorSettings = references.indicatorSettings;
            screenShakeSettings = references.screenShakeSettings;
            uiManagerPrefab = references.uiManagerPrefab;
            useUIToolkitHUD = references.useUIToolkitHUD;
            uiToolkitHudRoot = references.uiToolkitHudRoot;
            transitionController = references.transitionController;
            draftUIPrefab = references.draftUIPrefab;
            useUIToolkitDraft = references.useUIToolkitDraft;
            uiToolkitDraftRoot = references.uiToolkitDraftRoot;
            placementPreviewPrefab = references.placementPreviewPrefab;
            gridCellMarkerPrefab = references.gridCellMarkerPrefab;
            var profile = NodeWar.Lobby.PlayerProfile.Instance;
            settingsStore = profile != null ? (IGameSettingsStore)profile : new DefaultSettingsStore();
        }

        internal void Awake()
        {
            startup = new MatchStartupSequence(UnpauseTickDriver);
            Application.runInBackground = true;

            if (balance == null) { Debug.LogError("[GameManager] GameBalance not assigned!"); return; }
            if (boardConfig == null) { Debug.LogError("[GameManager] BoardConfig not assigned!"); return; }

            MatchFactory.Configure(balance.Data, boardConfig.Data);
            NodeWar.View.WaterQuality.Bind(settingsStore);
            terrainView = NodeWar.View.BoardTerrainView.Create(boardConfig, settingsStore);
            terrainView.transform.SetParent(host.transform, false);

            // The lobby's handshake advertised the shared asset's hash. Playing
            // anything else would pass the handshake and desync mid-match.
            if (NodeWar.Network.LocalBuildIdentity.ContentHashOf(balance)
                != NodeWar.Network.LocalBuildIdentity.Current.content)
                Debug.LogError("[GameManager] GameBalance '" + balance.name + "' is not the shared balance ("
                    + NodeWar.Config.GameBalance.SharedResourceName + ") the handshake advertised. Peers will desync.");

            state.defaultLinkWeight = boardConfig.Data.defaultLinkWeight;

            inputBuffer = new InputBuffer();

            cameraController = FindAnyObjectByType<CameraController>();
            if (cameraController != null)
            {
                cameraController.InitializeSides(boardConfig);
                cameraController.POVChanged += OnPOVChanged;
            }

            // Wire transition controller events
            if (transitionController != null)
            {
                transitionController.OnRequestPlayerSideSwitch += OnPlayerSideChanged;
                transitionController.OnStartupTransitionComplete += OnTransitionComplete;
            }

            MatchConnection match = MatchConnection.Instance;

            if (match != null && (match.isBotMatch || match.isNetworked))
                StartDraftPhase(match);
            else
                SkipDraftAndInitialize();
        }

        private void StartDraftPhase(MatchConnection match)
        {
            startup.StartDraft();

            GameObject draftGO = new GameObject("DraftManager");
            draftManager = draftGO.AddComponent<DraftManager>();

            NodeWar.Contracts.LoadoutData loadout = (match != null) ? match.loadout : new NodeWar.Contracts.LoadoutData();

            // The presenter is attached before Initialize: local and bot matches
            // begin the initial reveal inside it, and a presenter attached later
            // never sees ShowInitialReveal. Presenter.Initialize only stores the
            // manager and builds its own UI; it reads no draft state.
            draftPresenter = CreateDraftPresenter(match);

            if (draftPresenter != null)
            {
                draftPresenter.Initialize(draftManager, match.isNetworked ? match.localPlayerID : 0);
                draftManager.SetDraftUI(draftPresenter);
            }

            draftManager.Initialize(
                boardConfig,
                match.isNetworked ? match.networkManager : null,
                match.isNetworked ? match.localPlayerID : 0,
                match.isNetworked,
                match.isBotMatch,
                cameraController,
                gridCellMarkerPrefab,
                loadout,
                terrainView
            );

            draftManager.OnDraftComplete += OnDraftComplete;
            draftManager.OnDraftDisconnect += OnDraftDisconnect;

            // The record counts the match as started once both confirmed the
            // connection, which is before the draft, so the server must hear
            // from this player from here on, or a hold claim could be made
            // against them mid-draft.
            if (match.isNetworked && match.isRanked && !string.IsNullOrEmpty(match.matchId))
            {
                presenceHeartbeat = new NodeWar.Backend.PresenceHeartbeat(
                    NodeWar.Backend.BackendServices.RankedMatch, match.matchId);
                presenceHeartbeat.Decided += OnDecidedByServer;
                presenceHeartbeat.ReachabilityChanged += OnReachabilityChanged;
            }
        }

        private IDraftPresenter CreateDraftPresenter(MatchConnection match)
        {
            if (useUIToolkitDraft)
            {
                if (uiToolkitDraftRoot == null)
                {
                    Debug.LogWarning("[GameManager] useUIToolkitDraft is on but no " +
                                     "uiToolkitDraftRoot is assigned. Keeping the uGUI draft. " +
                                     "Run Tools > Node War > Set Up UI Toolkit Draft.");
                }
                else
                {
                    uiToolkitDraftRoot.SetActive(true);

                    IDraftPresenter presenter =
                        uiToolkitDraftRoot.GetComponent<NodeWar.UI.DraftScreenController>();

                    if (presenter != null) return presenter;

                    Debug.LogError("[GameManager] uiToolkitDraftRoot has no " +
                                   "DraftScreenController. Keeping the uGUI draft.");
                    uiToolkitDraftRoot.SetActive(false);
                }
            }
            else if (uiToolkitDraftRoot != null)
            {
                uiToolkitDraftRoot.SetActive(false);
            }

            if (draftUIPrefab == null) return null;

            GameObject uiGO = Instantiate(draftUIPrefab);
            return uiGO.GetComponent<NodeWar.UI.DraftUI>();
        }

        // Whichever draft surface drew this match. Held rather than searched for
        // later: the uGUI one is a prefab instance and the UI Toolkit one is a
        // scene object, so there is no one FindAnyObjectByType that finds both.
        private IDraftPresenter draftPresenter;

        private NodeWar.Contracts.LoadoutData cachedLocalLoadout;
        private NodeWar.Contracts.LoadoutData cachedRemoteLoadout;
        private int cachedLocalPlayerID;
        private bool hasCachedLoadouts;

        // The match log of a drafted match. Testing mode does not start recording.
        private NodeWar.MatchLog.MatchRecorder recorder;

        private void OnDraftComplete(DraftResult result)
        {
            pendingDraftResult = result;
            startup.CompleteDraft();

            // Capture loadouts before destroying DraftManager
            if (draftManager != null)
            {
                cachedLocalLoadout = draftManager.GetLocalLoadout();
                cachedRemoteLoadout = draftManager.GetRemoteLoadout();
                cachedLocalPlayerID = draftManager.LocalPlayerID;
                hasCachedLoadouts = true;
            }

            if (draftManager != null)
            {
                Destroy(draftManager.gameObject);
                draftManager = null;
            }

            InitializeFromDraftResult(result);
        }

        private void OnDraftDisconnect()
        {
            Debug.LogError("[GameManager] Draft disconnected.");
            draftPresenter?.SweepOut();
            if (draftPresenter is MonoBehaviour presenter) presenter.gameObject.SetActive(false);
            if (draftManager != null)
            {
                Destroy(draftManager.gameObject);
                draftManager = null;
            }
            ShowDisconnect();
        }

        private void InitializeFromDraftResult(DraftResult result)
        {
            MatchFactory.Fill(state, balance.Data, boardConfig.Data, result.placements, BuildPlayerSetups());
            terrainView.ShowMatch(result.placements);
            SetCameraHomeAnchors();
            InitializeInputSystems();

            MatchConnection match = MatchConnection.Instance;

            if (match != null && match.isNetworked)
            {
                StartNetworkPlay(match);
            }
            else
            {
                System.Action beforeEachTick = NoBot;
                if (match != null && match.isBotMatch)
                {
                    botPlayer = new NodeWar.Input.BotPlayer(state, inputBuffer, 1, boardConfig.Data.defaultLinkWeight, balance.Data);
                    debugPlayerSwitch.LockToPlayer(0);
                    beforeEachTick = botPlayer.Evaluate;
                }

                StartLocalPlay(beforeEachTick);
            }

            BeginRecording(match, result);

            SpawnNodeViews();
            SpawnVillagerViews();
            trackedVillagerCount = state.villagers.Length;

            debugPlayerSwitch.OnPlayerSwitched += OnPlayerSideChanged;

            InitializeUI();

            // Begin transition sequence
            BeginPostDraftTransition(match);
        }

        private void BeginPostDraftTransition(MatchConnection match)
        {
            startup.BeginPostDraftTransition(transitionController != null, () =>
            {
                if (cameraController != null)
                    cameraController.SetDraftMode(false);

                // Placeholders outlive the draft surface: the transition dissolves
                // them as the real nodes arrive.
                List<GameObject> placeholders =
                    draftPresenter != null ? draftPresenter.GetPersistentPlacements() : null;

                int localPID = (match != null && match.isNetworked) ? match.localPlayerID : 0;

                if (transitionController != null)
                    transitionController.PlayPostDraftTransition(
                        localPID, placeholders, nodePresentations, state, boardConfig);
                else
                    OnPlayerSideChanged(localPID);
            });
        }

        private void OnTransitionComplete()
        {
            startup.CompleteTransition();
        }

        private void UnpauseTickDriver()
        {
            if (localDriver != null) localDriver.Unpause(Time.time, Time.realtimeSinceStartup);
            if (lockstep != null) lockstep.Unpause(Time.time, Time.realtimeSinceStartup);
        }

        private void SkipDraftAndInitialize()
        {
            startup.SkipDraftAndInitialize(InitializeTestingMatch);
        }

        private void InitializeTestingMatch()
        {
            DraftPlacement[] placements = DraftPlanner.TestingPlacements(boardConfig.Data);
            MatchFactory.Fill(state, balance.Data, boardConfig.Data, placements, BuildPlayerSetups());
            terrainView.ShowMatch(placements);
            SetCameraHomeAnchors();
            InitializeInputSystems();

            MatchConnection match = MatchConnection.Instance;
            if (match != null && match.isNetworked)
                StartNetworkPlay(match);
            else
                StartLocalPlay(NoBot);

            SpawnNodeViews();
            SpawnVillagerViews();
            trackedVillagerCount = state.villagers.Length;

            debugPlayerSwitch.OnPlayerSwitched += OnPlayerSideChanged;
            OnPlayerSideChanged(debugPlayerSwitch.GetCurrentPlayerID());

            InitializeUI();

            // Just play the startup animation, no countdown sequence
            if (transitionController != null)
                transitionController.PlayNodeStartupWave(nodePresentations, state, boardConfig);
        }

        internal void Update()
        {
            // Must run before the matchPhase early return below: it pumps packets
            // and heartbeats while paused during draft transitions, and keeps the
            // end card's heartbeat, resend and emote link alive after game over.
            if (lockstep != null && lockstepNetwork != null)
                lockstep.Advance(Time.time, Time.realtimeSinceStartup, Time.deltaTime, Time.unscaledDeltaTime);
            if (localDriver != null)
                localDriver.Advance(Time.time, Time.realtimeSinceStartup, Time.deltaTime, Time.unscaledDeltaTime);

            // Outlives the match: the end card keeps asking until the server decides.
            if (rankedResult != null && rankedResult.IsActive)
                rankedResult.Tick(Time.realtimeSinceStartup);

            if (disconnectHold != null && disconnectHold.IsHolding && !gameOverHandled)
                disconnectHold.Tick(Time.realtimeSinceStartup);
            else if (presenceHeartbeat != null && !gameOverHandled)
                presenceHeartbeat.Tick(Time.realtimeSinceStartup);

            if (matchPhase != MatchPhase.Playing) return;

            // Spawn views for bonus villagers created mid-game
            if (state.villagers.Length > trackedVillagerCount)
            {
                SpawnNewVillagerViews(trackedVillagerCount, state.villagers.Length);
                trackedVillagerCount = state.villagers.Length;
            }

            if (state.gameOver && !gameOverHandled)
            {
                gameOverHandled = true;
                FinishRecording(NodeWar.MatchLog.MatchEndReason.Win, state.winnerID);
                ShowGameOver();
            }
        }

        // After Update, so the inputs, resends, heartbeats and emotes it queued leave this frame.
        internal void LateUpdate()
        {
            if (lockstep != null && lockstepNetwork != null) lockstep.Flush();
        }

        private NodeWar.Input.PointerGestureSource gestureSource;
        private NodeWar.Input.TapRouter tapRouter;
        private NodeWar.Input.HitFlashRouter hitFlashRouter;

        private void InitializeInputSystems()
        {
            villagerPositioners = new NodeWar.View.VillagerPositioner[state.nodes.Length];
            worldPicking = new NodeWar.View.WorldPicking(villagerPositioners);
            selectionSystem = host.AddComponent<SelectionSystem>();
            selectionSystem.Initialize(state, 0);

            commandSystem = host.AddComponent<CommandSystem>();
            commandSystem.Initialize(state, inputBuffer, selectionSystem, 0);

            debugPlayerSwitch = host.AddComponent<DebugPlayerSwitch>();
            debugPlayerSwitch.Initialize(selectionSystem, commandSystem);

            // The only thing that sets outline intents. Built here so it exists
            // before the views that register with it, and fed the same
            // SelectionSystem the tap path uses -- hover and selection then
            // agree about ownership by construction rather than by two copies
            // of the same rule.
            outlineDriver = host.AddComponent<NodeWar.View.OutlineDriver>();
            outlineDriver.Initialize(state, selectionSystem, Camera.main, balance.Data.claimThreshold);
            debugPlayerSwitch.OnPlayerSwitched += outlineDriver.OnPlayerSideChanged;

            // Selection and move orders share one pointer reader.
            // The router is wired in InitializeUI, once the panel exists.
            gestureSource = host.AddComponent<NodeWar.Input.PointerGestureSource>();
            gestureSource.Initialize(Camera.main, worldPicking, settingsStore);

            tapRouter = host.AddComponent<NodeWar.Input.TapRouter>();

            // Built before villagers spawn so the flash components they get on
            // creation have a router to reach them through.
            hitFlashRouter = host.AddComponent<NodeWar.Input.HitFlashRouter>();
            hitFlashRouter.Initialize(gestureSource);

            // Lasso completion goes straight to the selection owner. Only
            // *taps* need arbitration -- a lasso has one meaning, so routing it
            // through TapRouter would add indirection without removing any.
            selectionSystem.SetGestureSource(gestureSource);

            // Opponent villagers are not tap targets; presses fall through them
            // to the node beneath.
            gestureSource.SetVillagerFilter(selectionSystem.IsSelectable);
            gestureSource.SetSelectedFilter(selectionSystem.IsSelected);

            // One-finger drag pans the board. Middle-mouse still works for
            // desktop habit, but this is the path that exists on a phone.
            if (cameraController != null)
                cameraController.SetGestureSource(gestureSource);

            CreateSelectionLasso();
            CreateMovementPathRenderer();
        }

        private void CreateMovementPathRenderer()
        {
            GameObject routesGO = new GameObject("MovementRoutes");
            pathRenderer = routesGO.AddComponent<NodeWar.View.MovementPathRenderer>();

            // Read straight from the cross-scene MatchConnection rather than
            // waiting on OnPlayerSideChanged: DebugPlayerSwitch.LockToPlayer
            // fires that event before GameManager subscribes to it, so a
            // networked player 1 would otherwise be left watching player 0
            // routes. The event still corrects the Tab-key debug switch.
            MatchConnection match = MatchConnection.Instance;
            int localPID = (match != null && match.isNetworked) ? match.localPlayerID : 0;
            pathRenderer.Initialize(state, localPID, pathCurveSettings,
                                    opponentRouteSettings, tickProvider, Camera.main, settingsStore);
            pathRenderer.SetVillagerPositioners(villagerPositioners);

            // The provisional route between issuing a move and lockstep
            // applying it. A child of the routes object so it shares its
            // lifetime and the material it borrows.
            pendingOrderView = routesGO.AddComponent<NodeWar.View.PendingOrderView>();
            pendingOrderView.Initialize(state, localPID, pathCurveSettings, pathRenderer);
            pendingOrderView.SetVillagerPositioners(villagerPositioners);
            pendingOrderView.SetVillagerTransforms(villagerTransforms);
            if (commandSystem != null)
            {
                commandSystem.MoveIssued += pendingOrderView.OnMoveIssued;
                commandSystem.OrderDragBegan += pendingOrderView.BeginHover;
                commandSystem.OrderDragHover += pendingOrderView.SetHoverNode;
                commandSystem.OrderDragEnded += pendingOrderView.EndHover;
            }
        }

        private void OnPlayerSideChanged(int playerID)
        {
            MatchConnection match = MatchConnection.Instance;
            NodeWar.View.ViewerMode mode = (match != null && match.isSpectator)
                ? NodeWar.View.ViewerMode.Spectator
                : NodeWar.View.ViewerMode.Player;

            if (cameraController != null)
                cameraController.SetViewer(mode, playerID);

            if (pathRenderer != null)
                pathRenderer.SetPlayerID(playerID);

            if (pendingOrderView != null)
                pendingOrderView.SetPlayerID(playerID);
        }

        private void OnPOVChanged(Quaternion orientation)
        {
            if (nodePresentations == null) return;

            for (int i = 0; i < nodePresentations.Length; i++)
            {
                if (nodePresentations[i] != null)
                    nodePresentations[i].SetPOV(orientation);
            }
        }

        internal void OnDestroy()
        {
            // Quitting or any other scene change mid-match. A no-op once the
            // match has ended some other way.
            FinishRecording(NodeWar.MatchLog.MatchEndReason.Abandoned, -1);

            // An answer landing after the scene is gone must not reach its HUD.
            if (rankedResult != null) rankedResult.Stop();

            if (cameraController != null)
                cameraController.POVChanged -= OnPOVChanged;

            if (indicatorDirector != null) indicatorDirector.Dispose();
            if (screenShake != null) screenShake.Dispose();

            localDriver = null;
            lockstep = null;
            lockstepNetwork = null;
        }

        private static void NoBot() { }

        private void StartLocalPlay(System.Action beforeEachTick)
        {
            localDriver = new LocalTickDriver(state, inputBuffer, TicksPerSecond, beforeEachTick);
            localDriver.HashComputed += (tick, hash) => Debug.Log("[HASH] Tick " + tick + " Hash: " + hash);
            tickProvider = localDriver;
            if (debugPlayerSwitch != null)
                debugPlayerSwitch.ConfigurePlaytestDebug(PlaytestDebugAllowed, DebugSuddenDeathNow);
        }

        private bool PlaytestDebugAllowed()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            MatchConnection match = MatchConnection.Instance;
            return PlaytestDebugMath.Allowed(true, match != null && match.isNetworked,
                tickProvider is LocalTickDriver && lockstep == null, matchPhase == MatchPhase.Playing,
                state == null || state.gameOver);
#else
            return false;
#endif
        }

        private void DebugSuddenDeathNow()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!PlaytestDebugAllowed() || balance == null) return;
            if (!PlaytestDebugMath.TrySuddenDeathInFiveSeconds(balance.Data, state.tickCount, out GameBalanceData debugBalance))
            {
                Debug.LogWarning("[Playtest] Sudden death unavailable: balance has no valid breach/sudden-death schedule.");
                return;
            }
            // Explicit local-debug exception: install a copy through the existing path,
            // never mutate SimulationState or the serialized balance asset.
            GameSimulation.SetBalance(debugBalance);
            if (uiToolkitHud != null) uiToolkitHud.SetDebugBalance(debugBalance);
            Debug.LogWarning("[Playtest] Sudden death in 5s. Balance hash no longer matches the asset/handshake/export: " +
                BalanceHasher.Hash(balance.Data) + " -> " + BalanceHasher.Hash(debugBalance) +
                ". Local debug only; recorded replays are not valid for this override.");
#endif
        }

        private void StartNetworkPlay(MatchConnection match)
        {
            if (debugPlayerSwitch != null) debugPlayerSwitch.ConfigurePlaytestDebug(null, null);
            int localPlayerID = match.localPlayerID;
            NetworkManager netManager = match.networkManager;

            debugPlayerSwitch.LockToPlayer(localPlayerID);

            lockstepNetwork = netManager;
            lockstep = new LockstepCore(UnityLockstepLog.Write);
            lockstep.Initialize(state, inputBuffer, new NetworkManagerTransport(netManager),
                localPlayerID, TicksPerSecond, Time.time, Time.realtimeSinceStartup);
            lockstep.HoldStarted += OnHoldStarted;
            lockstep.HoldEnded += OnHoldEnded;
            lockstep.OnDesync += OnDesyncDetected;
            lockstep.RolledBack += OnRolledBack;
            lockstep.SpeculationChanged += OnSpeculationChanged;
            tickProvider = lockstep;

            // A ranked match has a server record to ask; a private one runs the
            // same stages on the clock alone.
            bool ranked = match.isRanked && !string.IsNullOrEmpty(match.matchId);
            disconnectHold = ranked
                ? new NodeWar.Backend.DisconnectHold(NodeWar.Backend.BackendServices.RankedMatch, match.matchId)
                : new NodeWar.Backend.DisconnectHold(null, null);
            disconnectHold.Changed += OnHoldChanged;

            Debug.Log("[GameManager] Network match started. Local player: " + localPlayerID);
        }

        private NodeWar.Backend.DisconnectHold disconnectHold;
        private NodeWar.Backend.PresenceHeartbeat presenceHeartbeat;

        private void OnRolledBack(int villagerCount)
        {
            if (villagerTransforms == null || villagerCount >= villagerTransforms.Length)
            {
                trackedVillagerCount = Mathf.Min(trackedVillagerCount, villagerCount);
                return;
            }

            for (int i = villagerCount; i < villagerTransforms.Length; i++)
            {
                if (villagerTransforms[i] == null) continue;
                // Off now, not at the end of the frame: a view's Update later in
                // this frame would read past the shortened villager array.
                villagerTransforms[i].gameObject.SetActive(false);
                Destroy(villagerTransforms[i].gameObject);
            }

            System.Array.Resize(ref villagerTransforms, villagerCount);
            System.Array.Resize(ref villagerOutlines, villagerCount);
            trackedVillagerCount = villagerCount;

            selectionSystem.DropVillagersFrom(villagerCount);
            selectionSystem.SetVillagerTransforms(villagerTransforms);
            gestureSource.SetVillagerTransforms(villagerTransforms);
            if (outlineDriver != null) outlineDriver.SetVillagerGroups(villagerOutlines);
            if (hitFlashRouter != null) hitFlashRouter.SetVillagerTransforms(villagerTransforms);
            if (indicatorDirector != null) indicatorDirector.SetVillagerTransforms(villagerTransforms);
        }

        private void OnSpeculationChanged(bool speculating)
        {
            // Off whatever else happened: EndMatch ends a speculation after the
            // match is already over, and the banner must not outlive it.
            if (uiToolkitHud != null) uiToolkitHud.ShowConnectionBanner(speculating && !gameOverHandled);

            // Ranked only: ask the server now, once a second while the pill is
            // up, so the side that dropped is told it was them.
            if (presenceHeartbeat == null) return;
            presenceHeartbeat.Urgent = speculating;
            if (speculating) presenceHeartbeat.ProbeNow(Time.realtimeSinceStartup);
        }

        private void OnReachabilityChanged(bool unreachable)
        {
            if (uiToolkitHud != null) uiToolkitHud.SetConnectionBannerSelfOffline(unreachable);
        }

        private void OnHoldStarted()
        {
            if (gameOverHandled) return;
            Debug.LogWarning("[GameManager] Opponent silent; holding.");

            // The uGUI HUD has no hold overlay, so disconnect ends immediately.
            if (uiToolkitHud == null)
            {
                OnNetworkDisconnect();
                return;
            }
            disconnectHold.Start(Time.realtimeSinceStartup, presenceHeartbeat != null && presenceHeartbeat.Unreachable);
        }

        private void OnHoldEnded()
        {
            Debug.Log("[GameManager] Connection back; resuming.");
            disconnectHold.Resume();
        }

        private void OnHoldChanged(NodeWar.Backend.HoldStatus status)
        {
            if (uiToolkitHud == null || gameOverHandled) return;

            switch (status.Stage)
            {
                case NodeWar.Backend.HoldStage.None:
                    uiToolkitHud.HideHold();
                    break;
                case NodeWar.Backend.HoldStage.Resolved:
                    EndByHold(status);
                    break;
                default:
                    MatchPresentationData.ShowHold(uiToolkitHud, status);
                    break;
            }
        }

        private void EndByHold(NodeWar.Backend.HoldStatus status)
        {
            gameOverHandled = true;
            lockstep.EndMatch();
            if (presenceHeartbeat != null) presenceHeartbeat.Stop();

            int viewer = ViewerPlayerID();
            int opponent = 1 - viewer;
            string title;
            string sub;
            bool won = false;
            int winner = -1;
            NodeWar.MatchLog.MatchEndReason reason = NodeWar.MatchLog.MatchEndReason.Disconnect;

            switch (status.Ending)
            {
                case NodeWar.Backend.HoldEnding.Won:
                    title = "Victory"; sub = "Your opponent left the match."; won = true; winner = viewer;
                    break;
                case NodeWar.Backend.HoldEnding.OpponentSurrendered:
                    title = "Victory"; sub = "Your opponent surrendered."; won = true; winner = viewer;
                    reason = NodeWar.MatchLog.MatchEndReason.Surrender;
                    break;
                case NodeWar.Backend.HoldEnding.Lost:
                    title = "Defeat"; winner = opponent;
                    sub = status.Result?.cause == NodeWar.Backend.MatchEndCause.BothLeft
                        ? "You both disconnected. Your opponent's Core had more health."
                        : status.Result?.cause == NodeWar.Backend.MatchEndCause.Abandoned
                            ? "You disconnected, and your opponent claimed the win."
                            : "You were away too long.";
                    break;
                case NodeWar.Backend.HoldEnding.Surrendered:
                    title = "Defeat"; sub = "You surrendered."; winner = opponent;
                    reason = NodeWar.MatchLog.MatchEndReason.Surrender;
                    break;
                case NodeWar.Backend.HoldEnding.Voided:
                    title = "No result"; sub = "The connection between you broke. The match doesn't count.";
                    break;
                case NodeWar.Backend.HoldEnding.ConnectionLost:
                    title = "Disconnected"; sub = "Your connection was lost.";
                    break;
                default:
                    title = "Disconnected"; sub = "Your opponent didn't come back.";
                    break;
            }

            FinishRecording(reason, winner);
            if (transitionController != null)
                transitionController.PlayNodeBreakdownWave(nodePresentations, state);
            uiToolkitHud.ShowMatchEndWith(viewer, title, won, sub);
        }

        private async void OnSurrenderConfirmed()
        {
            MatchConnection match = MatchConnection.Instance;
            if (gameOverHandled || match == null || !match.isRanked || string.IsNullOrEmpty(match.matchId)) return;

            NodeWar.Backend.LeaveMatchResult result;
            try
            {
                result = await NodeWar.Backend.BackendServices.RankedMatch.LeaveAsync(match.matchId, true);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[GameManager] Surrender failed: " + e.Message);
                if (owner != null && uiToolkitHud != null) uiToolkitHud.SurrenderFailed("Couldn't reach the server. Try again.");
                return;
            }

            if (owner == null) return;
            if (gameOverHandled)
            {
                // The match ended while the call was out. If the server took the
                // surrender, that is the result that counts, so the card says so
                // rather than the tally's Victory. The rank block shows the rest.
                if (result?.outcome == NodeWar.Backend.LeaveOutcome.Cleared && uiToolkitHud != null)
                    uiToolkitHud.ShowMatchEndWith(ViewerPlayerID(), "Defeat", false, "You surrendered.");
                return;
            }
            if (result?.outcome != NodeWar.Backend.LeaveOutcome.Cleared)
            {
                if (uiToolkitHud != null)
                    uiToolkitHud.SurrenderFailed(string.IsNullOrEmpty(result?.message) ? "Couldn't surrender." : result.message);
                return;
            }

            EndByHold(new NodeWar.Backend.HoldStatus
            {
                Stage = NodeWar.Backend.HoldStage.Resolved,
                Ending = NodeWar.Backend.HoldEnding.Surrendered
            });
        }

        internal void OnApplicationPause(bool paused)
        {
            if (paused || gameOverHandled || disconnectHold == null || !disconnectHold.IsRanked) return;
            MatchConnection match = MatchConnection.Instance;
            if (match == null || string.IsNullOrEmpty(match.matchId)) return;
            _ = CheckDecidedAfterPauseAsync(match.matchId);
        }

        private async System.Threading.Tasks.Task CheckDecidedAfterPauseAsync(string matchId)
        {
            NodeWar.Backend.MatchResultView result;
            try { result = await NodeWar.Backend.BackendServices.RankedMatch.GetResultAsync(matchId); }
            catch (System.Exception) { return; } // Offline: the hold will say so.

            if (owner == null || !NodeWar.Backend.DisconnectHold.IsTerminal(result)) return;
            OnDecidedByServer(result);
        }

        private void OnDecidedByServer(NodeWar.Backend.MatchResultView result)
        {
            if (owner == null || gameOverHandled || uiToolkitHud == null) return;
            // Decided during the draft: there is no board or lockstep core to end yet.
            if (lockstep == null) return;
            EndByHold(new NodeWar.Backend.HoldStatus
            {
                Stage = NodeWar.Backend.HoldStage.Resolved,
                Ending = NodeWar.Backend.DisconnectHold.EndingFor(result),
                Result = result
            });
        }

        private void OnNetworkDisconnect()
        {
            Debug.LogError("[GameManager] Opponent disconnected.");
            if (gameOverHandled) return;
            gameOverHandled = true;
            lockstep.EndMatch();
            FinishRecording(NodeWar.MatchLog.MatchEndReason.Disconnect, -1);
            ShowDisconnect();
        }

        private void OnDesyncDetected(int tick)
        {
            Debug.LogError("[GameManager] DESYNC at tick " + tick + "! Determinism bug exists.");

            // The lockstep core reports its tick index; the log counts ticks completed.
            if (recorder != null) recorder.RecordDesync(tick + 1);
        }

        private void BeginRecording(MatchConnection match, DraftResult result)
        {
            int localPlayer = match.isNetworked ? match.localPlayerID : 0;
            string localId = NodeWar.Backend.BackendServices.Account.Current.PlayerId ?? "";
            BuildIdentity build = LocalBuildIdentity.Current;

            // A ranked match's ID and roster come from the server's match record,
            // in its order, which the referee checks. Anything else is local: the
            // opponent's Player ID never crosses the wire.
            bool ranked = match.isRanked && match.playerIds != null && match.playerIds.Length == 2;

            var header = new NodeWar.MatchLog.MatchLogHeader
            {
                protocol = build.protocol,
                sim = build.sim,
                content = build.content,
                matchId = ranked ? match.matchId : System.Guid.NewGuid().ToString("N"),
                playerIds = ranked
                    ? (string[])match.playerIds.Clone()
                    : new[] { localPlayer == 0 ? localId : "", localPlayer == 1 ? localId : "" },
                localPlayer = (byte)localPlayer,
                startUnixSeconds = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                kind = match.isNetworked ? NodeWar.MatchLog.MatchKind.Networked : NodeWar.MatchLog.MatchKind.Bot
            };

            var loadouts = new NodeWar.MatchLog.PlayerLoadout[2];
            for (int p = 0; p < 2; p++)
                loadouts[p] = new NodeWar.MatchLog.PlayerLoadout
                {
                    suits = (int[])state.players[p].draftedSuits.Clone(),
                    districts = (int[])state.players[p].draftedDistricts.Clone(),
                    suitEras = (int[])state.players[p].suitEras?.Clone(),
                    districtEras = (int[])state.players[p].districtEras?.Clone(),
                    skins = LoadoutForPlayer(p, match.loadout).skinIDs
                };

            recorder = new NodeWar.MatchLog.MatchRecorder(header, LocalBuildIdentity.SetupFor(boardConfig.MapId),
                boardConfig.Data, loadouts,
                result.placements ?? new DraftPlacement[0]);

            if (lockstep != null)
            {
                lockstep.CommandsApplied += recorder.RecordTick;
                lockstep.HashComputed += recorder.RecordHash;
            }
            else
            {
                localDriver.CommandsApplied += recorder.RecordTick;
                localDriver.HashComputed += recorder.RecordHash;
            }
        }

        private void FinishRecording(NodeWar.MatchLog.MatchEndReason reason, int winner)
        {
            if (recorder == null || recorder.IsFinished) return;

            recorder.Finish(new NodeWar.MatchLog.MatchResult
            {
                reason = reason,
                winner = winner,
                endTick = state.tickCount,
                finalHash = SimulationStateHasher.ComputeHash(state),
                firstDesyncTick = -1
            });
            byte[] log = recorder.ToBytes();
            NodeWar.Backend.LocalMatchLogStore.Save(recorder.Log.header.matchId, log);

            // Only a match the server created is reported. Bot and private matches
            // have no record, so there is nothing to settle and nothing to send.
            // Kept until the server answers, then uploaded; a failed upload is
            // retried from the lobby and before the next ranked queue. Not
            // awaited: the upload must outlive this scene.
            MatchConnection match = MatchConnection.Instance;
            if (match != null && match.isRanked && !string.IsNullOrEmpty(match.matchId))
            {
                NodeWar.Backend.PendingRankedReports.Add(
                    NodeWar.Backend.BackendServices.Account.Current?.PlayerId, match.matchId, log);
                _ = NodeWar.Backend.PendingRankedReports.RetryAsync();
                TrackRankedResult(match.matchId);
            }
        }

        private NodeWar.Backend.RankedResultTracker rankedResult;

        private void TrackRankedResult(string matchId)
        {
            if (uiToolkitHud == null || rankedResult != null) return;

            rankedResult = new NodeWar.Backend.RankedResultTracker(NodeWar.Backend.BackendServices.RankedMatch);
            rankedResult.Changed += status => MatchPresentationData.ShowRankedResult(uiToolkitHud, status);
            rankedResult.Start(matchId, Time.realtimeSinceStartup);
        }

        private void CreateSelectionLasso()
        {
            GameObject lassoGO = new GameObject("SelectionLasso");
            lassoGO.AddComponent<LineRenderer>();
            SelectionLasso lasso = lassoGO.AddComponent<SelectionLasso>();
            lasso.Initialize(gestureSource, Camera.main);

            // Separate object: the cue sits on the ground plane under the
            // finger, while the lasso line is projected near the camera.
            GameObject cueGO = new GameObject("LassoArmedCue");
            LassoArmedCue cue = cueGO.AddComponent<LassoArmedCue>();
            cue.Initialize(gestureSource, Camera.main, cameraController);
        }

        private int ViewerPlayerID()
        {
            MatchConnection match = MatchConnection.Instance;
            if (match != null && match.isNetworked) return match.localPlayerID;

            return debugPlayerSwitch != null ? debugPlayerSwitch.GetCurrentPlayerID() : 0;
        }

        private void ShowGameOver()
        {
            if (transitionController != null)
                transitionController.PlayNodeBreakdownWave(nodePresentations, state);

            int viewer = ViewerPlayerID();

            if (uiToolkitHud != null)
            {
                uiToolkitHud.ShowMatchEnd(viewer);
                return;
            }

            if (gameOverPanel == null)
            {
                Debug.LogWarning("[GameManager] GameOverPanel not found.");
                return;
            }

            gameOverPanel.ShowResult(state, viewer, balance.Data.breachThreshold);
        }

        private void ShowDisconnect()
        {
            int viewer = ViewerPlayerID();

            // A draft disconnect happens before InitializeUI has resolved either presenter.
            bool hasMatchTally = NodeWar.View.DisconnectPresentation.HasMatchTally(state);
            if (uiToolkitHud == null && useUIToolkitHUD && uiToolkitHudRoot != null)
            {
                uiToolkitHud = uiToolkitHudRoot.GetComponent<GameplayHUDController>();
                if (uiToolkitHud != null)
                {
                    uiToolkitHudRoot.SetActive(true);
                    uiToolkitHud.ReturnToLobby += ReturnToLobby;
                }
            }

            if (uiToolkitHud != null)
            {
                uiToolkitHud.ShowDisconnected(viewer);
                return;
            }

            if (gameOverPanel == null && !hasMatchTally && uiManagerPrefab != null)
            {
                GameOverPanel template = uiManagerPrefab.GetComponentInChildren<GameOverPanel>(true);
                if (template != null)
                {
                    gameOverPanel = Instantiate(template);
                    gameOverPanel.gameObject.SetActive(true);
                    gameOverPanel.OnReturnToLobby += ReturnToLobby;
                }
            }
            if (gameOverPanel == null)
            {
                Debug.LogWarning("[GameManager] GameOverPanel not found.");
                return;
            }

            if (hasMatchTally)
            {
                gameOverPanel.ShowDisconnected(state, viewer, balance.Data.breachThreshold);
                return;
            }

            // A disconnect during the draft, before any simulation exists.
            gameOverPanel.Show("DISCONNECTED", new Color(1f, 0.8f, 0.2f),
                               "Opponent has disconnected.");
        }

        private void ReturnToLobby()
        {
            FinishRecording(NodeWar.MatchLog.MatchEndReason.Abandoned, -1);
            if (MatchConnection.Instance != null)
                MatchConnection.Instance.Shutdown();
            SceneTransition.Load("Lobby");
        }

        private void InitializeUI()
        {
            host.AddComponent<MatchPresentationData>();
            if (uiManagerPrefab == null)
            {
                Debug.LogError("[GameManager] uiManagerPrefab not assigned!");
                return;
            }

            GameObject uiGO = Instantiate(uiManagerPrefab);
            uiGO.name = "UIManager";

            hudManager = uiGO.GetComponent<HUDManager>();
            if (hudManager != null)
                hudManager.Initialize(state, debugPlayerSwitch, balance.Data.breachThreshold);

            nodePanelManager = uiGO.GetComponentInChildren<NodePanelManager>();
            if (outlineDriver != null) outlineDriver.BindPanel(nodePanelManager);
            if (nodePanelManager != null)
                nodePanelManager.Initialize(state, inputBuffer, selectionSystem, debugPlayerSwitch,
                                            tickProvider, balance.Data);

            // After the node panel, not before: the new HUD subscribes to it,
            // and suppressing a manager that has not been initialised would hand
            // the sheet an event source with no simulation behind it.
            ApplyHUDStackChoice(uiGO);

            gameOverPanel = uiGO.GetComponentInChildren<GameOverPanel>(true);
            if (gameOverPanel != null)
                gameOverPanel.OnReturnToLobby += ReturnToLobby;
            else
                Debug.LogWarning("[GameManager] GameOverPanel not found in UIManager prefab.");

            WireGestureRouting();
        }

        private void ApplyHUDStackChoice(GameObject uiGO)
        {
            // Begin with a working legacy band; every validation failure keeps it.
            if (hudManager != null) hudManager.enabled = true;
            if (uiToolkitHudRoot != null) uiToolkitHudRoot.SetActive(false);
            Canvas legacyCanvas = null;
            Canvas[] canvases = uiGO.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].gameObject.name != "HUD_Canvas") continue;
                legacyCanvas = canvases[i];
                legacyCanvas.gameObject.SetActive(true);
                break;
            }

            if (!useUIToolkitHUD)
            {
                return;
            }

            if (uiToolkitHudRoot == null)
            {
                Debug.LogWarning("[GameManager] useUIToolkitHUD is on but no uiToolkitHudRoot " +
                                 "is assigned. Keeping the uGUI HUD. Run " +
                                 "Tools > Node War > Set Up UI Toolkit HUD.");
                return;
            }

            if (legacyCanvas == null)
            {
                Debug.LogError("[GameManager] Could not find HUD_Canvas in the UI prefab, so the " +
                               "uGUI HUD cannot be hidden. Leaving the UI Toolkit HUD off rather " +
                               "than drawing both.");
                return;
            }

            uiToolkitHud = uiToolkitHudRoot.GetComponent<GameplayHUDController>();

            if (uiToolkitHud == null)
            {
                Debug.LogWarning("[GameManager] uiToolkitHudRoot has no GameplayHUDController.");
                return;
            }

            uiToolkitHudRoot.SetActive(true);

            // The settings card's routes toggle writes the same
            // OpponentRouteSettings instance the path renderer reads every
            // frame. Bound here rather than where the renderer is created,
            // because InitializeInputSystems runs before InitializeUI and
            // uiToolkitHud is still null at that point.
            uiToolkitHud.BindRouteSettings(opponentRouteSettings);
            uiToolkitHud.BindBreachCues(breachCues);

            uiToolkitHud.Initialize(state, debugPlayerSwitch, balance.Data.breachThreshold,
                                    inputBuffer, tickProvider, balance.Data, nodePanelManager,
                                    selectionSystem, settingsStore);

            uiToolkitHud.ReturnToLobby += ReturnToLobby;

            // The zoom readout and the zoom handle. Without this the handle
            // still takes the press but has nothing to drive, and says so.
            uiToolkitHud.BindCamera(cameraController);

            // Indicators hang off the tick loop, so they need the runner that
            // is actually driving this match; the views they anchor to exist
            // by now. Local player comes from the switch, which a networked
            // match has already locked.
            indicatorDirector = new NodeWar.View.IndicatorDirector(state, tickProvider, indicatorSettings,
                opponentRouteSettings,
                () => debugPlayerSwitch != null ? debugPlayerSwitch.GetCurrentPlayerID() : 0);
            indicatorDirector.SetVillagerPositioners(villagerPositioners);
            indicatorDirector.SetVillagerTransforms(villagerTransforms);
            uiToolkitHud.BindIndicators(indicatorDirector);

            // Same tick stream as the indicators, and the same local player.
            screenShake = new NodeWar.View.ScreenShakeDirector(state, tickProvider, screenShakeSettings,
                () => debugPlayerSwitch != null ? debugPlayerSwitch.GetCurrentPlayerID() : 0,
                (strength, seconds) => { if (cameraController != null) cameraController.Shake(strength, seconds); });

            MatchConnection emoteMatch = MatchConnection.Instance;
            // The hold overlay's button and the ranked surrender row. The hold
            // exists by now: StartNetworkPlay runs before InitializeUI.
            if (disconnectHold != null)
            {
                uiToolkitHud.HoldActionClicked += () => disconnectHold.Act(Time.realtimeSinceStartup);
                uiToolkitHud.SurrenderConfirmed += OnSurrenderConfirmed;
                uiToolkitHud.EnableSurrender(disconnectHold.IsRanked);
            }

            if (emoteMatch != null && emoteMatch.isNetworked)
                uiToolkitHud.BindEmotes(lockstep, () => emoteMatch.localPlayerID);
            else
                uiToolkitHud.BindEmotes(new LocalEmoteChannel(),
                    () => debugPlayerSwitch != null ? debugPlayerSwitch.GetCurrentPlayerID() : 0);

            // The countdown belongs to whichever stack is live, or two would
            // run at once. The uGUI prefab is used when this is not set.
            if (transitionController != null)
                transitionController.SetCountdownPresenter(uiToolkitHud);

            // Only hand the node panel over if the new sheet actually exists.
            // Without a layout assigned the uGUI panel keeps the job, which is
            // better than a tap that opens nothing at all.
            if (nodePanelManager != null)
                nodePanelManager.SetSuppressed(uiToolkitHud.HasNodeSheet);

            legacyCanvas.gameObject.SetActive(false);
            if (hudManager != null) hudManager.enabled = false;
        }

        private void WireGestureRouting()
        {
            if (gestureSource == null || tapRouter == null) return;

            tapRouter.Initialize(gestureSource, selectionSystem, commandSystem, nodePanelManager);
            tapRouter.SetCameraController(cameraController);

            if (selectionSystem != null) selectionSystem.SetGestureRouted(true);

            if (commandSystem != null)
            {
                commandSystem.SetGestureSource(gestureSource);
                commandSystem.SetGestureRouted(true);
            }

            if (nodePanelManager != null)
            {
                nodePanelManager.SetGestureRouted(true);
                nodePanelManager.SetGestureSource(gestureSource);
                nodePanelManager.SetCameraController(cameraController);
                nodePanelManager.SetNodeViews(nodeViews);
            }
        }

        private PlayerSetup[] BuildPlayerSetups()
        {
            MatchConnection match = MatchConnection.Instance;
            NodeWar.Contracts.LoadoutData loadout = (match != null)
                ? match.loadout
                : new NodeWar.Contracts.LoadoutData();

            var setups = new PlayerSetup[2];
            for (int p = 0; p < 2; p++)
            {
                NodeWar.Contracts.LoadoutData own = LoadoutForPlayer(p, loadout);
                setups[p] = new PlayerSetup
                {
                    suits = BuildDraftedSuits(p, loadout),
                    districts = BuildDraftedDistricts(p, loadout),
                    suitEras = own.suitEras,
                    districtEras = own.districtEras
                };
            }
            return setups;
        }

        private NodeWar.Contracts.LoadoutData LoadoutForPlayer(int playerID, NodeWar.Contracts.LoadoutData localLoadout)
        {
            if (hasCachedLoadouts)
                return NodeWar.Contracts.LoadoutData.Normalized(playerID == cachedLocalPlayerID
                    ? cachedLocalLoadout : cachedRemoteLoadout);

            // Without a connection, P1 must not inherit P0's high human deck.
            return playerID == 0 ? NodeWar.Contracts.LoadoutData.Normalized(localLoadout)
                : NodeWar.Contracts.LoadoutData.CreateEmpty();
        }

        private void SetCameraHomeAnchors()
        {
            if (cameraController == null) return;
            cameraController.SetHomeAnchor(0, CoreWorldPosition(state.players[0].coreNodeID));
            cameraController.SetHomeAnchor(1, CoreWorldPosition(state.players[1].coreNodeID));
        }

        private Vector3 CoreWorldPosition(int nodeID)
        {
            return new Vector3(
                state.nodes[nodeID].gridX * boardConfig.nodeScale,
                0f,
                state.nodes[nodeID].gridZ * boardConfig.nodeScale);
        }

        private int[] BuildDraftedSuits(int playerID, NodeWar.Contracts.LoadoutData localLoadout)
        {
            return NodeWar.Lobby.LoadoutMatchSetup.DraftedSuits(LoadoutForPlayer(playerID, localLoadout));
        }

        private int[] BuildDraftedDistricts(int playerID, NodeWar.Contracts.LoadoutData localLoadout)
        {
            return NodeWar.Lobby.LoadoutMatchSetup.DraftedDistricts(LoadoutForPlayer(playerID, localLoadout));
        }

        private NodeWar.View.DistrictVisual BoardVisualFor(DistrictType type)
        {
            return districtVisuals != null ? districtVisuals.For(type) : null;
        }

        private GameObject SpawnBoardNode(DistrictType type, Transform parent)
        {
            GameObject nodeGO = Instantiate(GetPrefabForDistrict(type), parent);
            NodeWar.View.BoardArtPlacer.Apply(nodeGO, BoardVisualFor(type));
            return nodeGO;
        }

        private GameObject GetPrefabForDistrict(DistrictType type)
        {
            GameObject prefab = null;
            switch (type)
            {
                case DistrictType.Core: prefab = nodePrefabCore; break;
                case DistrictType.Farm: prefab = nodePrefabFarm; break;
                case DistrictType.Mine: prefab = nodePrefabMine; break;
                case DistrictType.Village: prefab = nodePrefabVillage; break;
                case DistrictType.Barracks: prefab = nodePrefabBarracks; break;
                case DistrictType.Forge: prefab = nodePrefabForge; break;
                case DistrictType.Camp: prefab = nodePrefabCamp; break;
                case DistrictType.Shrine: prefab = nodePrefabShrine; break;
                case DistrictType.Arsenal: prefab = nodePrefabArsenal; break;
                case DistrictType.Sanctuary: prefab = nodePrefabSanctuary; break;
                case DistrictType.Watchtower: prefab = nodePrefabWatchtower; break;
                case DistrictType.Rampart: prefab = nodePrefabRampart; break;
                case DistrictType.Market: prefab = nodePrefabMarket; break;
                default: prefab = nodePrefabDefault; break;
            }
            NodeWar.View.DistrictVisual visual = BoardVisualFor(type);
            GameObject fromTable = visual != null ? visual.boardPrefab : null;
            return NodeWar.View.BoardArtRules.ChoosePrefab(fromTable, prefab, nodePrefabDefault, p => p != null);
        }

        private void SpawnNodeViews()
        {
            nodeParent = new GameObject("NodeViews").transform;
            nodePresentations = new NodeWar.View.NodePresentation[state.nodes.Length];
            nodeViews = new NodeWar.View.NodeView[state.nodes.Length];
            nodeOutlines = new OutlineGroup[state.nodes.Length];

            for (int i = 0; i < state.nodes.Length; i++)
            {
                NodeData node = state.nodes[i];
                NodeWar.View.DistrictVisual visual = BoardVisualFor(node.districtType);
                GameObject nodeGO = node.districtType == DistrictType.Pier &&
                    (visual == null || visual.boardPrefab == null)
                    ? NodeWar.View.BoardTerrainView.CreatePierNode(terrainView, node.gridX, node.gridZ, nodeParent)
                    : SpawnBoardNode(node.districtType, nodeParent);
                nodeGO.name = "NodeView_" + i + "_" + state.nodes[i].districtType.ToString();
                nodeGO.transform.position = new Vector3(
                    state.nodes[i].gridX * boardConfig.nodeScale,
                    0f,
                    state.nodes[i].gridZ * boardConfig.nodeScale);

                NodeWar.View.NodeView view = nodeGO.GetComponent<NodeWar.View.NodeView>();
                if (view != null)
                    view.Initialize(state, i, balance.Data.claimThreshold);
                nodeViews[i] = view;

                NodeWar.View.VillagerPositioner slotManager = nodeGO.GetComponent<NodeWar.View.VillagerPositioner>();
                if (slotManager == null)
                    slotManager = nodeGO.AddComponent<NodeWar.View.VillagerPositioner>();
                slotManager.Initialize(i, boardConfig.nodeScale);
                villagerPositioners[i] = slotManager;

                NodeWar.View.NodePresentation presentation = nodeGO.GetComponent<NodeWar.View.NodePresentation>();
                if (presentation == null)
                    presentation = nodeGO.AddComponent<NodeWar.View.NodePresentation>();
                nodePresentations[i] = presentation;

                // Nodes are built after the camera has settled on a side (the
                // draft's, or the skip-draft board's), and POVChanged only
                // reports later turns.
                if (cameraController != null)
                    presentation.SetPOV(cameraController.POV);

                // One group for the whole node: the ground quad and every
                // building sprite share an ID, so the seams between them grow
                // no line and the node reads as a single silhouette. The
                // move-order pulse ring is a LineRenderer and the claim bar a
                // CanvasRenderer, so neither is collected.
                nodeOutlines[i] = nodeGO.AddComponent<OutlineGroup>();

                NodeClaimBar claimBar = nodeGO.GetComponentInChildren<NodeClaimBar>();
                if (claimBar != null)
                    claimBar.Initialize(state, i, balance.Data);
            }

            SpawnBreachBars();
            for(int i=0;i<state.nodes.Length;i++)
                if(villagerPositioners[i]!=null && state.nodes[i].districtType==DistrictType.Storehouse)
                    villagerPositioners[i].gameObject.AddComponent<BankPips>().Initialize(state,i,boardConfig.nodeScale);

            if (outlineDriver != null) outlineDriver.SetNodeGroups(nodeOutlines);

            // Pre-hide all nodes. Transition controller reveals them during startup wave.
            for (int i = 0; i < nodePresentations.Length; i++)
            {
                if (nodePresentations[i] != null)
                    nodePresentations[i].SetHidden();
            }

            selectionSystem.SetWorldPicking(worldPicking);
            if (pathRenderer != null)
                pathRenderer.SetVillagerPositioners(villagerPositioners);
            if (pendingOrderView != null)
                pendingOrderView.SetVillagerPositioners(villagerPositioners);

            // Lets a move issued by node ID still fire the destination
            // highlight, which the raycast path got from the hit directly.
            if (commandSystem != null)
                commandSystem.SetOrderFeedback(new NodeWar.View.OrderFeedback(nodeViews));
        }

        private void SpawnBreachBars()
        {
            breachCues.breachBarMax = balance.Data.breachBarMax;
            if (breachCues.breachBarMax <= 0) return;

            for (int p = 0; p < state.players.Length; p++)
            {
                int core = state.players[p].coreNodeID;
                if (core < 0 || core >= villagerPositioners.Length || villagerPositioners[core] == null) continue;

                CoreBreachBar bar = villagerPositioners[core].gameObject.AddComponent<CoreBreachBar>();
                bar.Initialize(state, p, breachCues, boardConfig.nodeScale);
            }
        }

        private void SpawnVillagerViews()
        {
            villagerParent = new GameObject("VillagerViews").transform;
            villagerTransforms = new Transform[state.villagers.Length];
            villagerOutlines = new OutlineGroup[state.villagers.Length];

            for (int i = 0; i < state.villagers.Length; i++)
                SpawnSingleVillagerView(i);

            selectionSystem.SetVillagerTransforms(villagerTransforms);
            gestureSource.SetVillagerTransforms(villagerTransforms);
            if (outlineDriver != null) outlineDriver.SetVillagerGroups(villagerOutlines);
            if (pathRenderer != null)
                pathRenderer.SetTickProvider(tickProvider);
            if (pendingOrderView != null)
                pendingOrderView.SetVillagerTransforms(villagerTransforms);
            if (hitFlashRouter != null)
                hitFlashRouter.SetVillagerTransforms(villagerTransforms);
        }

        private void SpawnNewVillagerViews(int fromIndex, int toIndex)
        {
            Transform[] newArray = new Transform[toIndex];
            for (int i = 0; i < villagerTransforms.Length; i++)
                newArray[i] = villagerTransforms[i];
            villagerTransforms = newArray;

            // Grown in step. SpawnSingleVillagerView writes into this by index,
            // so a stale length here would silently stop outlining every
            // villager produced by a bonus spawn.
            OutlineGroup[] newOutlines = new OutlineGroup[toIndex];
            for (int i = 0; i < villagerOutlines.Length; i++)
                newOutlines[i] = villagerOutlines[i];
            villagerOutlines = newOutlines;

            for (int i = fromIndex; i < toIndex; i++)
                SpawnSingleVillagerView(i);

            selectionSystem.SetVillagerTransforms(villagerTransforms);
            gestureSource.SetVillagerTransforms(villagerTransforms);
            if (outlineDriver != null) outlineDriver.SetVillagerGroups(villagerOutlines);
            if (pathRenderer != null)
                pathRenderer.SetTickProvider(tickProvider);
            if (pendingOrderView != null)
                pendingOrderView.SetVillagerTransforms(villagerTransforms);
            if (hitFlashRouter != null)
                hitFlashRouter.SetVillagerTransforms(villagerTransforms);
            if (indicatorDirector != null)
                indicatorDirector.SetVillagerTransforms(villagerTransforms);
        }

        private void SpawnSingleVillagerView(int index)
        {
            GameObject villagerGO = Instantiate(villagerPrefab, villagerParent);
            villagerGO.name = "V_" + index + "_P" + state.villagers[index].ownerID +
                "_" + state.villagers[index].suit + "_" + state.villagers[index].state;

            if (index < villagerTransforms.Length)
                villagerTransforms[index] = villagerGO.transform;

            NodeWar.View.VillagerView view = villagerGO.GetComponent<NodeWar.View.VillagerView>();
            if (view != null)
            {
                view.Initialize(state, index);
                view.SetTickProvider(tickProvider);
                view.SetVillagerPositioners(villagerPositioners);
                view.SetPathCurveSettings(pathCurveSettings);
                view.SetBreachCueSettings(breachCues);

                NodeWar.View.VillagerFlash flash = villagerGO.AddComponent<NodeWar.View.VillagerFlash>();
                flash.Initialize(view, gestureSource != null
                    ? gestureSource.Thresholds.flashDuration
                    : 0.12f);
            }

            // Added at runtime, like the touch target below, so the villager
            // prefab needs no edit. The component collects its own silhouette
            // from the children on enable -- MeshRenderer and SpriteRenderer
            // only, so the health ring's CanvasRenderer stays out of it.
            if (index < villagerOutlines.Length)
                villagerOutlines[index] = villagerGO.AddComponent<OutlineGroup>();

            // Constant-size tap target, so a villager stays hittable at the far
            // end of the dolly range where its sprite is only a few pixels.
            NodeWar.View.VillagerTouchTarget touchTarget =
                villagerGO.AddComponent<NodeWar.View.VillagerTouchTarget>();
            touchTarget.Initialize(Camera.main, gestureSource != null
                ? gestureSource.Thresholds
                : null);

            VillagerHealthBar healthBar = villagerGO.GetComponentInChildren<VillagerHealthBar>();
            if (healthBar != null)
                healthBar.Initialize(state, index, view);
        }
    }
}
