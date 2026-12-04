using UnityEngine;
using static UnityEngine.Object;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Input;
using NodeWar.UI;
using NodeWar.Network;
using NodeWar.Contracts;

namespace NodeWar.Core
{
    internal sealed class MatchNetworkInstaller
    {
        // Network pacing is fixed independently of balance tuning.
        private const int TicksPerSecond = 10;
        internal LocalTickDriver localDriver;
        internal LockstepCore lockstep;
        internal NetworkManager lockstepNetwork;
        internal NodeWar.Input.BotPlayer botPlayer;
        internal bool gameOverHandled = false;
        internal NodeWar.Backend.DisconnectHold disconnectHold;
        internal NodeWar.Backend.PresenceHeartbeat presenceHeartbeat;
        private NodeWar.MatchLog.MatchRecorder recorder;
        internal NodeWar.Backend.RankedResultTracker rankedResult;
        internal int trackedVillagerCount;
        private readonly GameBalance balance;
        private readonly BoardConfig boardConfig;
        private readonly GameObject uiManagerPrefab;
        private readonly bool useUIToolkitHUD;
        private readonly GameObject uiToolkitHudRoot;
        private readonly MatchTransitionController transitionController;
        private readonly SimulationState state;
        private readonly InputBuffer inputBuffer;
        private readonly MonoBehaviour owner;
        private readonly MatchWorldInstaller world;
        private readonly MatchUIInstaller ui;
        private readonly System.Func<bool> PlaytestDebugAllowed;
        private readonly System.Action DebugSuddenDeathNow;
        private readonly System.Func<int, NodeWar.Contracts.LoadoutData, NodeWar.Contracts.LoadoutData> LoadoutForPlayer;

        internal MatchNetworkInstaller(GameBalance balance,
            BoardConfig boardConfig,
            GameObject uiManagerPrefab,
            bool useUIToolkitHUD,
            GameObject uiToolkitHudRoot,
            MatchTransitionController transitionController,
            SimulationState state,
            InputBuffer inputBuffer,
            MonoBehaviour owner,
            MatchWorldInstaller world,
            MatchUIInstaller ui,
            System.Func<bool> PlaytestDebugAllowed,
            System.Action DebugSuddenDeathNow,
            System.Func<int, NodeWar.Contracts.LoadoutData, NodeWar.Contracts.LoadoutData> LoadoutForPlayer)
        {
            this.balance = balance ?? throw new System.ArgumentNullException(nameof(balance));
            this.boardConfig = boardConfig ?? throw new System.ArgumentNullException(nameof(boardConfig));
            this.uiManagerPrefab = uiManagerPrefab;
            this.useUIToolkitHUD = useUIToolkitHUD;
            this.uiToolkitHudRoot = uiToolkitHudRoot;
            this.transitionController = transitionController;
            this.state = state ?? throw new System.ArgumentNullException(nameof(state));
            this.inputBuffer = inputBuffer ?? throw new System.ArgumentNullException(nameof(inputBuffer));
            this.owner = owner;
            this.world = world ?? throw new System.ArgumentNullException(nameof(world));
            this.ui = ui ?? throw new System.ArgumentNullException(nameof(ui));
            this.PlaytestDebugAllowed = PlaytestDebugAllowed ?? throw new System.ArgumentNullException(nameof(PlaytestDebugAllowed));
            this.DebugSuddenDeathNow = DebugSuddenDeathNow ?? throw new System.ArgumentNullException(nameof(DebugSuddenDeathNow));
            this.LoadoutForPlayer = LoadoutForPlayer ?? throw new System.ArgumentNullException(nameof(LoadoutForPlayer));
        }

        internal void StartLocalPlay(System.Action beforeEachTick)
        {
            localDriver = new LocalTickDriver(state, inputBuffer, TicksPerSecond, beforeEachTick);
            localDriver.HashComputed += (tick, hash) => Debug.Log("[HASH] Tick " + tick + " Hash: " + hash);
            world.tickProvider = localDriver;
            world.debugPlayerSwitch.ConfigurePlaytestDebug(PlaytestDebugAllowed, DebugSuddenDeathNow);
        }

        internal void StartNetworkPlay(MatchConnection match)
        {
            world.debugPlayerSwitch.ConfigurePlaytestDebug(null, null);
            int localPlayerID = match.localPlayerID;
            NetworkManager netManager = match.networkManager;

            world.debugPlayerSwitch.LockToPlayer(localPlayerID);

            lockstepNetwork = netManager;
            lockstep = new LockstepCore(UnityLockstepLog.Write);
            lockstep.Initialize(state, inputBuffer, new NetworkManagerTransport(netManager),
                localPlayerID, TicksPerSecond, Time.time, Time.realtimeSinceStartup);
            lockstep.HoldStarted += OnHoldStarted;
            lockstep.HoldEnded += OnHoldEnded;
            lockstep.OnDesync += OnDesyncDetected;
            lockstep.RolledBack += OnRolledBack;
            lockstep.SpeculationChanged += OnSpeculationChanged;
            world.tickProvider = lockstep;

            // A ranked match has a server record to ask; a private one runs the
            // same stages on the clock alone.
            bool ranked = match.isRanked && !string.IsNullOrEmpty(match.matchId);
            disconnectHold = ranked
                ? new NodeWar.Backend.DisconnectHold(NodeWar.Backend.BackendServices.RankedMatch, match.matchId)
                : new NodeWar.Backend.DisconnectHold(null, null);
            disconnectHold.Changed += OnHoldChanged;

            Debug.Log("[GameManager] Network match started. Local player: " + localPlayerID);
        }

        private void OnRolledBack(int villagerCount)
        {
            if (world.villagerTransforms == null || villagerCount >= world.villagerTransforms.Length)
            {
                trackedVillagerCount = Mathf.Min(trackedVillagerCount, villagerCount);
                return;
            }

            for (int i = villagerCount; i < world.villagerTransforms.Length; i++)
            {
                if (world.villagerTransforms[i] == null) continue;
                // Off now, not at the end of the frame: a view's Update later in
                // this frame would read past the shortened villager array.
                world.villagerTransforms[i].gameObject.SetActive(false);
                Destroy(world.villagerTransforms[i].gameObject);
            }

            System.Array.Resize(ref world.villagerTransforms, villagerCount);
            System.Array.Resize(ref world.villagerOutlines, villagerCount);
            trackedVillagerCount = villagerCount;

            world.selectionSystem.DropVillagersFrom(villagerCount);
            world.selectionSystem.SetVillagerTransforms(world.villagerTransforms);
            world.gestureSource.SetVillagerTransforms(world.villagerTransforms);
            world.outlineDriver.SetVillagerGroups(world.villagerOutlines);
            world.hitFlashRouter.SetVillagerTransforms(world.villagerTransforms);
            if (ui.indicatorDirector != null) ui.indicatorDirector.SetVillagerTransforms(world.villagerTransforms);
        }

        private void OnSpeculationChanged(bool speculating)
        {
            // Off whatever else happened: EndMatch ends a speculation after the
            // match is already over, and the banner must not outlive it.
            if (ui.uiToolkitHud != null) ui.uiToolkitHud.ShowConnectionBanner(speculating && !gameOverHandled);

            if (presenceHeartbeat == null) return;
            presenceHeartbeat.Urgent = speculating;
            if (speculating) presenceHeartbeat.ProbeNow(Time.realtimeSinceStartup);
        }

        internal void OnReachabilityChanged(bool unreachable)
        {
            if (ui.uiToolkitHud != null) ui.uiToolkitHud.SetConnectionBannerSelfOffline(unreachable);
        }

        private void OnHoldStarted()
        {
            if (gameOverHandled) return;
            Debug.LogWarning("[GameManager] Opponent silent; holding.");

            // The uGUI HUD has no hold overlay, so disconnect ends immediately.
            if (ui.uiToolkitHud == null)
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
            if (ui.uiToolkitHud == null || gameOverHandled) return;

            switch (status.Stage)
            {
                case NodeWar.Backend.HoldStage.None:
                    ui.uiToolkitHud.HideHold();
                    break;
                case NodeWar.Backend.HoldStage.Resolved:
                    EndByHold(status);
                    break;
                default:
                    MatchPresentationData.ShowHold(ui.uiToolkitHud, status);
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
                transitionController.PlayNodeBreakdownWave(world.nodePresentations, state);
            ui.uiToolkitHud.ShowMatchEndWith(viewer, title, won, sub);
        }

        internal async void OnSurrenderConfirmed()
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
                if (owner != null && ui.uiToolkitHud != null) ui.uiToolkitHud.SurrenderFailed("Couldn't reach the server. Try again.");
                return;
            }

            if (owner == null) return;
            if (gameOverHandled)
            {
                // The match ended while the call was out. If the server took the
                // surrender, that is the result that counts, so the card says so
                // rather than the tally's Victory. The rank block shows the rest.
                if (result?.outcome == NodeWar.Backend.LeaveOutcome.Cleared && ui.uiToolkitHud != null)
                    ui.uiToolkitHud.ShowMatchEndWith(ViewerPlayerID(), "Defeat", false, "You surrendered.");
                return;
            }
            if (result?.outcome != NodeWar.Backend.LeaveOutcome.Cleared)
            {
                if (ui.uiToolkitHud != null)
                    ui.uiToolkitHud.SurrenderFailed(string.IsNullOrEmpty(result?.message) ? "Couldn't surrender." : result.message);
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

        internal void OnDecidedByServer(NodeWar.Backend.MatchResultView result)
        {
            if (owner == null || gameOverHandled || ui.uiToolkitHud == null) return;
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

        internal void BeginRecording(MatchConnection match, DraftResult result)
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

        internal void FinishRecording(NodeWar.MatchLog.MatchEndReason reason, int winner)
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

        private void TrackRankedResult(string matchId)
        {
            if (ui.uiToolkitHud == null || rankedResult != null) return;

            rankedResult = new NodeWar.Backend.RankedResultTracker(NodeWar.Backend.BackendServices.RankedMatch);
            rankedResult.Changed += status => MatchPresentationData.ShowRankedResult(ui.uiToolkitHud, status);
            rankedResult.Start(matchId, Time.realtimeSinceStartup);
        }

        private int ViewerPlayerID()
        {
            MatchConnection match = MatchConnection.Instance;
            if (match != null && match.isNetworked) return match.localPlayerID;

            return world.debugPlayerSwitch != null ? world.debugPlayerSwitch.GetCurrentPlayerID() : 0;
        }

        internal void ShowGameOver()
        {
            if (transitionController != null)
                transitionController.PlayNodeBreakdownWave(world.nodePresentations, state);

            int viewer = ViewerPlayerID();

            if (ui.uiToolkitHud != null)
            {
                ui.uiToolkitHud.ShowMatchEnd(viewer);
                return;
            }

            if (ui.gameOverPanel == null)
            {
                Debug.LogWarning("[GameManager] GameOverPanel not found.");
                return;
            }

            ui.gameOverPanel.ShowResult(state, viewer, balance.Data.breachThreshold);
        }

        internal void ShowDisconnect()
        {
            int viewer = ViewerPlayerID();

            // A draft disconnect happens before InitializeUI has resolved either presenter.
            bool hasMatchTally = NodeWar.View.DisconnectPresentation.HasMatchTally(state);
            if (ui.uiToolkitHud == null && useUIToolkitHUD && uiToolkitHudRoot != null)
            {
                ui.uiToolkitHud = uiToolkitHudRoot.GetComponent<GameplayHUDController>();
                if (ui.uiToolkitHud != null)
                {
                    uiToolkitHudRoot.SetActive(true);
                    ui.uiToolkitHud.ReturnToLobby += ReturnToLobby;
                }
            }

            if (ui.uiToolkitHud != null)
            {
                ui.uiToolkitHud.ShowDisconnected(viewer);
                return;
            }

            if (ui.gameOverPanel == null && !hasMatchTally && uiManagerPrefab != null)
            {
                GameOverPanel template = uiManagerPrefab.GetComponentInChildren<GameOverPanel>(true);
                if (template != null)
                {
                    ui.gameOverPanel = Instantiate(template);
                    ui.gameOverPanel.gameObject.SetActive(true);
                    ui.gameOverPanel.OnReturnToLobby += ReturnToLobby;
                }
            }
            if (ui.gameOverPanel == null)
            {
                Debug.LogWarning("[GameManager] GameOverPanel not found.");
                return;
            }

            if (hasMatchTally)
            {
                ui.gameOverPanel.ShowDisconnected(state, viewer, balance.Data.breachThreshold);
                return;
            }

            // A disconnect during the draft, before any simulation exists.
            ui.gameOverPanel.Show("DISCONNECTED", new Color(1f, 0.8f, 0.2f),
                               "Opponent has disconnected.");
        }

        internal void ReturnToLobby()
        {
            FinishRecording(NodeWar.MatchLog.MatchEndReason.Abandoned, -1);
            if (MatchConnection.Instance != null)
                MatchConnection.Instance.Shutdown();
            SceneTransition.Load("Lobby");
        }
    }
}
