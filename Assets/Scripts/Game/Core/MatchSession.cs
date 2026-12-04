using UnityEngine;
using static UnityEngine.Object;
using NodeWar.Settings;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Input;
using NodeWar.Debugging;
using NodeWar.UI;
using NodeWar.Network;
using System.Collections.Generic;
using MatchPhase = NodeWar.Core.MatchStartupSequence.MatchPhase;
using NodeWar.Contracts;

namespace NodeWar.Core
{
    internal sealed class MatchSession
    {
        private MatchWorldInstaller world;
        private MatchUIInstaller ui;
        private MatchNetworkInstaller runtime;
        private readonly References references;
        private readonly GameBalance balance;
        private readonly BoardConfig boardConfig;

        private readonly NodeWar.View.BreachCueSettings breachCues = new NodeWar.View.BreachCueSettings();

        private readonly GameObject uiManagerPrefab;

        private readonly bool useUIToolkitHUD;

        private readonly GameObject uiToolkitHudRoot;

        private readonly MatchTransitionController transitionController;

        private readonly GameObject draftUIPrefab;

        private readonly bool useUIToolkitDraft;

        private readonly GameObject uiToolkitDraftRoot;

        private readonly GameObject gridCellMarkerPrefab;

        private readonly SimulationState state = new SimulationState();
        internal SimulationState State => state;

        private CameraController cameraController;

        private InputBuffer inputBuffer;

        private DraftManager draftManager;
        private NodeWar.View.BoardTerrainView terrainView;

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
            internal GameObject gridCellMarkerPrefab;
        }

        private readonly MonoBehaviour owner;
        private readonly GameObject host;
        private readonly IGameSettingsStore settingsStore;

        internal MatchSession(MonoBehaviour owner, References references)
        {
            this.owner = owner != null ? owner : throw new System.ArgumentNullException(nameof(owner));
            host = owner.gameObject;
            this.references = references ?? throw new System.ArgumentNullException(nameof(references));
            balance = references.balance;
            boardConfig = references.boardConfig;
            uiManagerPrefab = references.uiManagerPrefab;
            useUIToolkitHUD = references.useUIToolkitHUD;
            uiToolkitHudRoot = references.uiToolkitHudRoot;
            transitionController = references.transitionController;
            draftUIPrefab = references.draftUIPrefab;
            useUIToolkitDraft = references.useUIToolkitDraft;
            uiToolkitDraftRoot = references.uiToolkitDraftRoot;
            gridCellMarkerPrefab = references.gridCellMarkerPrefab;
            var profile = NodeWar.Lobby.PlayerProfile.Instance;
            settingsStore = profile != null ? (IGameSettingsStore)profile : new DefaultSettingsStore();
        }

        internal void Awake()
        {
            startup = new MatchStartupSequence(UnpauseTickDriver);
            Application.runInBackground = true;

            if (balance == null) throw new System.InvalidOperationException("GameBalance not assigned.");
            if (boardConfig == null) throw new System.InvalidOperationException("BoardConfig not assigned.");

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

            if (transitionController != null)
            {
                transitionController.OnRequestPlayerSideSwitch += OnPlayerSideChanged;
                transitionController.OnStartupTransitionComplete += OnTransitionComplete;
            }

            world = new MatchWorldInstaller(
                balance, boardConfig, references.nodePrefabDefault, references.nodePrefabCore,
                references.nodePrefabFarm, references.nodePrefabMine, references.nodePrefabVillage,
                references.nodePrefabBarracks, references.nodePrefabForge, references.nodePrefabCamp,
                references.nodePrefabShrine, references.nodePrefabArsenal, references.nodePrefabSanctuary,
                references.nodePrefabWatchtower, references.nodePrefabRampart, references.nodePrefabMarket,
                references.districtVisuals, references.villagerPrefab, references.pathCurveSettings,
                references.opponentRouteSettings, breachCues, state, cameraController, inputBuffer, CreatePierNode, host,
                settingsStore);
            ui = new MatchUIInstaller(
                balance, references.opponentRouteSettings, references.indicatorSettings,
                references.screenShakeSettings, breachCues, uiManagerPrefab, useUIToolkitHUD, uiToolkitHudRoot,
                transitionController, state, cameraController, inputBuffer, host, settingsStore, world,
                () => runtime.ReturnToLobby(), () => runtime.OnSurrenderConfirmed());
            runtime = new MatchNetworkInstaller(
                balance, boardConfig, uiManagerPrefab, useUIToolkitHUD, uiToolkitHudRoot, transitionController, state,
                inputBuffer, owner, world, ui, PlaytestDebugAllowed, DebugSuddenDeathNow, LoadoutForPlayer);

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

            NodeWar.Contracts.LoadoutData loadout = match.loadout;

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
                runtime.presenceHeartbeat = new NodeWar.Backend.PresenceHeartbeat(
                    NodeWar.Backend.BackendServices.RankedMatch, match.matchId);
                runtime.presenceHeartbeat.Decided += runtime.OnDecidedByServer;
                runtime.presenceHeartbeat.ReachabilityChanged += runtime.OnReachabilityChanged;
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

        private void OnDraftComplete(DraftResult result)
        {
            startup.CompleteDraft();

            cachedLocalLoadout = draftManager.GetLocalLoadout();
            cachedRemoteLoadout = draftManager.GetRemoteLoadout();
            cachedLocalPlayerID = draftManager.LocalPlayerID;
            hasCachedLoadouts = true;

            Destroy(draftManager.gameObject);
            draftManager = null;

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
            runtime.ShowDisconnect();
        }

        private void InitializeFromDraftResult(DraftResult result)
        {
            MatchFactory.Fill(state, balance.Data, boardConfig.Data, result.placements, BuildPlayerSetups());
            terrainView.ShowMatch(result.placements);
            SetCameraHomeAnchors();
            world.InitializeInputSystems();

            MatchConnection match = MatchConnection.Instance;

            if (match != null && match.isNetworked)
            {
                runtime.StartNetworkPlay(match);
            }
            else
            {
                System.Action beforeEachTick = NoBot;
                if (match != null && match.isBotMatch)
                {
                    runtime.botPlayer = new NodeWar.Input.BotPlayer(state, inputBuffer, 1, boardConfig.Data.defaultLinkWeight, balance.Data);
                    world.debugPlayerSwitch.LockToPlayer(0);
                    beforeEachTick = runtime.botPlayer.Evaluate;
                }

                runtime.StartLocalPlay(beforeEachTick);
            }

            runtime.BeginRecording(match, result);

            world.SpawnNodeViews();
            world.SpawnVillagerViews();
            runtime.trackedVillagerCount = state.villagers.Length;

            world.debugPlayerSwitch.OnPlayerSwitched += OnPlayerSideChanged;

            ui.InitializeUI(runtime.lockstep, runtime.disconnectHold);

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
                        localPID, placeholders, world.nodePresentations, state, boardConfig);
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
            if (runtime.localDriver != null) runtime.localDriver.Unpause(Time.time, Time.realtimeSinceStartup);
            if (runtime.lockstep != null) runtime.lockstep.Unpause(Time.time, Time.realtimeSinceStartup);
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
            world.InitializeInputSystems();

            MatchConnection match = MatchConnection.Instance;
            if (match != null && match.isNetworked)
                runtime.StartNetworkPlay(match);
            else
                runtime.StartLocalPlay(NoBot);

            world.SpawnNodeViews();
            world.SpawnVillagerViews();
            runtime.trackedVillagerCount = state.villagers.Length;

            world.debugPlayerSwitch.OnPlayerSwitched += OnPlayerSideChanged;
            OnPlayerSideChanged(world.debugPlayerSwitch.GetCurrentPlayerID());

            ui.InitializeUI(runtime.lockstep, runtime.disconnectHold);

            if (transitionController != null)
                transitionController.PlayNodeStartupWave(world.nodePresentations, state, boardConfig);
        }

        internal void Update()
        {
            // Must run before the matchPhase early return below: it pumps packets
            // and heartbeats while paused during draft transitions, and keeps the
            // end card's heartbeat, resend and emote link alive after game over.
            if (runtime.lockstep != null && runtime.lockstepNetwork != null)
                runtime.lockstep.Advance(Time.time, Time.realtimeSinceStartup, Time.deltaTime, Time.unscaledDeltaTime);
            if (runtime.localDriver != null)
                runtime.localDriver.Advance(Time.time, Time.realtimeSinceStartup, Time.deltaTime, Time.unscaledDeltaTime);

            // Outlives the match: the end card keeps asking until the server decides.
            if (runtime.rankedResult != null && runtime.rankedResult.IsActive)
                runtime.rankedResult.Tick(Time.realtimeSinceStartup);

            if (runtime.disconnectHold != null && runtime.disconnectHold.IsHolding && !runtime.gameOverHandled)
                runtime.disconnectHold.Tick(Time.realtimeSinceStartup);
            else if (runtime.presenceHeartbeat != null && !runtime.gameOverHandled)
                runtime.presenceHeartbeat.Tick(Time.realtimeSinceStartup);

            if (matchPhase != MatchPhase.Playing) return;

            if (state.villagers.Length > runtime.trackedVillagerCount)
            {
                world.SpawnNewVillagerViews(runtime.trackedVillagerCount, state.villagers.Length, ui.indicatorDirector);
                runtime.trackedVillagerCount = state.villagers.Length;
            }

            if (state.gameOver && !runtime.gameOverHandled)
            {
                runtime.gameOverHandled = true;
                runtime.FinishRecording(NodeWar.MatchLog.MatchEndReason.Win, state.winnerID);
                runtime.ShowGameOver();
            }
        }

        internal void OnApplicationPause(bool paused) => runtime?.OnApplicationPause(paused);

        // Flush after Update so packets queued this frame leave together.
        internal void LateUpdate()
        {
            if (runtime.lockstep != null && runtime.lockstepNetwork != null) runtime.lockstep.Flush();
        }

        private void OnPlayerSideChanged(int playerID)
        {
            MatchConnection match = MatchConnection.Instance;
            NodeWar.View.ViewerMode mode = (match != null && match.isSpectator)
                ? NodeWar.View.ViewerMode.Spectator
                : NodeWar.View.ViewerMode.Player;

            if (cameraController != null)
                cameraController.SetViewer(mode, playerID);

            if (world.pathRenderer != null)
                world.pathRenderer.SetPlayerID(playerID);

            if (world.pendingOrderView != null)
                world.pendingOrderView.SetPlayerID(playerID);
        }

        private void OnPOVChanged(Quaternion orientation)
        {
            if (world == null || world.nodePresentations == null) return;

            for (int i = 0; i < world.nodePresentations.Length; i++)
            {
                if (world.nodePresentations[i] != null)
                    world.nodePresentations[i].SetPOV(orientation);
            }
        }

        internal void OnDestroy()
        {
            if (runtime == null) return;
            // Quitting or any other scene change mid-match. A no-op once the
            // match has ended some other way.
            runtime.FinishRecording(NodeWar.MatchLog.MatchEndReason.Abandoned, -1);

            // An answer landing after the scene is gone must not reach its HUD.
            if (runtime.rankedResult != null) runtime.rankedResult.Stop();

            if (cameraController != null)
                cameraController.POVChanged -= OnPOVChanged;

            if (ui.indicatorDirector != null) ui.indicatorDirector.Dispose();
            if (ui.screenShake != null) ui.screenShake.Dispose();

            runtime.localDriver = null;
            runtime.lockstep = null;
            runtime.lockstepNetwork = null;
        }

        private static void NoBot() { }

        private bool PlaytestDebugAllowed()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            MatchConnection match = MatchConnection.Instance;
            return PlaytestDebugMath.Allowed(true, match != null && match.isNetworked,
                world.tickProvider is LocalTickDriver && runtime.lockstep == null, matchPhase == MatchPhase.Playing,
                state.gameOver);
#else
            return false;
#endif
        }

        private void DebugSuddenDeathNow()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!PlaytestDebugAllowed()) return;
            if (!PlaytestDebugMath.TrySuddenDeathInFiveSeconds(balance.Data, state.tickCount, out GameBalanceData debugBalance))
            {
                Debug.LogWarning("[Playtest] Sudden death unavailable: balance has no valid breach/sudden-death schedule.");
                return;
            }
            // Explicit local-debug exception: install a copy through the existing path,
            // never mutate SimulationState or the serialized balance asset.
            GameSimulation.SetBalance(debugBalance);
            if (ui.uiToolkitHud != null) ui.uiToolkitHud.SetDebugBalance(debugBalance);
            Debug.LogWarning("[Playtest] Sudden death in 5s. Balance hash no longer matches the asset/handshake/export: " +
                BalanceHasher.Hash(balance.Data) + " -> " + BalanceHasher.Hash(debugBalance) +
                ". Local debug only; recorded replays are not valid for this override.");
#endif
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

        private GameObject CreatePierNode(int gridX, int gridZ, Transform parent)
        {
            return NodeWar.View.BoardTerrainView.CreatePierNode(terrainView, gridX, gridZ, parent);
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

    }
}
