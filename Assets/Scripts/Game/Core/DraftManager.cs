using UnityEngine;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Network;
using System.Collections.Generic;
using static NodeWar.Config.BoardConfig;
using NodeWar.Contracts;

namespace NodeWar.Core
{
    public class DraftManager : MonoBehaviour, NodeWar.UI.IDraftInteraction
    {
        [Header("Timing")]
        [Tooltip("Duration of the initial reveal phase (cores dropping in) before turns begin.")]
        [SerializeField] private float initialRevealDuration = 2.0f;
        [Tooltip("Seconds into the bot's turn before it places. Prevents instant feel.")]
        [SerializeField] private float botTurnPlacementDelay = 1.0f;

        [Header("Networking")]
        [Tooltip("Seconds between heartbeat packets during draft.")]
        [SerializeField] private float heartbeatInterval = 0.5f;
        [Tooltip("Seconds without receiving data before declaring opponent disconnected.")]
        [SerializeField] private float disconnectTimeout = 5.0f;
        [Tooltip("Seconds to wait for a peer that has sent nothing yet, such as one still loading the scene.")]
        [SerializeField] private float firstContactTimeout = 60.0f;

        [Header("Grid Markers")]
        [Tooltip("Y offset for placement grid markers. Slightly below ground to avoid z-fighting with previews.")]
        [SerializeField] private float gridMarkerYOffset = -0.05f;

        // Configuration (set via Initialize)
        private BoardConfig boardConfig;
        private NetworkManager networkManager;
        private int localPlayerID;
        private bool isNetworked;
        private bool isBotMatch;
        private CameraController cameraController;
        private GameObject placementGridCellPrefab;

        // Loadout exchange
        private NodeWar.Contracts.LoadoutData localLoadout;
        private NodeWar.Contracts.LoadoutData remoteLoadout;
        private bool remoteLoadoutReceived;

        // Map and rules agreement. A networked draft does nothing until it holds: the host
        // proposes, the guest verifies against the shipped catalog, and every draft packet
        // that arrives before then is ignored (its sender keeps resending it).
        private SetupAgreement setupAgreement;
        private bool draftHandshakeSent;

        // State
        private DraftState draftState;
        private float turnTimer;
        private bool localReady;
        private bool remoteReady;
        private float lastHeartbeatTime;
        private float lastReceiveTime;
        private bool peerHeardFrom;

        // Retain and resend until acknowledged, as in LockstepCore.
        private const float RESEND_INTERVAL = 0.1f;
        private byte[] pendingReady;
        private byte[] pendingLoadout;
        private byte[] pendingPlacement;
        private int pendingPlacementCount;
        private float lastResendTime;

        // Reveal
        private float revealTimer;

        // Bot
        private bool botTurnHandled = false;

        // UI. The interface, not the uGUI class: two draft surfaces are live at
        // once and the turn machine must not know which one is drawing.
        private IDraftPresenter draftUI;

        private NodeWar.View.BoardTerrainView terrainView;
        private int highlightedPick = -1;
        public System.Action<DraftResult> OnDraftComplete;
        public System.Action OnDraftDisconnect;

        public DraftState State => draftState;
        public int LocalPlayerID => localPlayerID;

        public void Initialize(BoardConfig config, NetworkManager netManager,
                    int playerID, bool networked, bool botMatch,
                    CameraController camController, GameObject gridCellPrefab,
                    NodeWar.Contracts.LoadoutData loadout, NodeWar.View.BoardTerrainView terrain)
        {
            boardConfig = config ?? throw new System.ArgumentNullException(nameof(config));
            if (networked && !botMatch && netManager == null)
                throw new System.ArgumentNullException(nameof(netManager));
            if (draftUI == null)
                throw new System.InvalidOperationException("Attach the draft presenter before initialization.");
            networkManager = netManager;
            localPlayerID = playerID;
            isNetworked = networked;
            isBotMatch = botMatch;
            cameraController = camController ?? throw new System.ArgumentNullException(nameof(camController));
            placementGridCellPrefab = gridCellPrefab;
            localLoadout = loadout;
            remoteLoadout = NodeWar.Contracts.LoadoutData.CreateEmpty();
            remoteLoadoutReceived = false;

            float now = Time.time;
            lastHeartbeatTime = now;
            lastReceiveTime = now;
            lastResendTime = now;
            peerHeardFrom = false;
            if (isNetworked && !isBotMatch) networkManager.ResetDraftDelivery();

            // The draft state holds the board, with the Cores already standing. Every question
            // about where a district may go is answered by it, through PlacementLegality.
            draftState = new DraftState(config.Data);
            terrainView = terrain ?? throw new System.ArgumentNullException(nameof(terrain));

            // Each player drafts looking at their own half, from the side the
            // match will give them.
            cameraController.SetDraftMode(true,
                cameraController.ResolveViewer(NodeWar.View.ViewerMode.Player, localPlayerID));

            // Networked matches require ready handshake; local/bot skip straight to reveal
            if (!isNetworked || isBotMatch)
            {
                localReady = true;
                remoteReady = true;
                remoteLoadoutReceived = true;
                // Bot gets no loadout nodes (only base draft nodes)
                BeginInitialReveal();
            }
            else
            {
                draftState.phase = DraftPhase.WaitingForReady;
                draftUI.ShowWaiting(true);
                localReady = false;
                remoteReady = false;
                remoteLoadoutReceived = false;
                draftHandshakeSent = false;
                setupAgreement = localPlayerID == 0
                    ? SetupAgreement.Host(LocalBuildIdentity.SetupFor(config.MapId))
                    : SetupAgreement.Guest(PremadeMaps.Catalog, LocalBuildIdentity.Current.sim,
                        LocalBuildIdentity.Current.content);
                SendSetupIfPending();
            }

            SpawnPlacementGrid();
        }

        public void SetDraftUI(IDraftPresenter ui)
        {
            draftUI = ui ?? throw new System.ArgumentNullException(nameof(ui));
        }

        private void Update()
        {
            if (isNetworked && !isBotMatch)
            {
                ProcessIncomingPackets();
                if (!enabled) return;
                ResendIfNeeded();
                SendHeartbeatIfNeeded();
                if (CheckDisconnect()) return;
            }

            switch (draftState.phase)
            {
                case DraftPhase.WaitingForReady:
                    if (localReady && remoteReady && (remoteLoadoutReceived || !isNetworked || isBotMatch))
                        BeginInitialReveal();
                    break;
                case DraftPhase.InitialReveal:
                    UpdateInitialReveal();
                    break;
                case DraftPhase.ActiveDraft:
                    UpdateActiveDraft();
                    break;
                case DraftPhase.Complete:
                    if (pendingReady == null && pendingLoadout == null && pendingPlacement == null)
                        FinishDraft();
                    break;
            }
        }

        private void BeginInitialReveal()
        {
            draftState.phase = DraftPhase.InitialReveal;
            revealTimer = 0f;

            draftUI.ShowWaiting(false);

            // Both loadouts are now known - rebuild slots with full information
            draftState.player0Picks = BuildPlayerPicks(0);
            draftState.player1Picks = BuildPlayerPicks(1);

            draftUI.ShowInitialReveal(boardConfig.Data.initialPlacements);
        }

        private void UpdateInitialReveal()
        {
            revealTimer += Time.deltaTime;
            if (revealTimer >= initialRevealDuration)
                BeginActiveDraft();
        }

        private void BeginActiveDraft()
        {
            draftState.phase = DraftPhase.ActiveDraft;
            draftState.currentTurnPlayerID = 0; // P0 always drafts first
            draftState.turnNumber = 0;

            if (draftState.IsDraftFinished())
            {
                CompleteDraft();
                return;
            }

            if (!draftState.AdvanceToNextValidTurn())
            {
                CompleteDraft();
                return;
            }
            turnTimer = boardConfig.draftTurnDuration;
            RefreshHighlights();

            draftUI.SweepIn(draftState, localPlayerID);
        }

        private void UpdateActiveDraft()
        {
            // A player can have consecutive turns when the other has no pieces.
            // Wait for delivery before starting another, preserving placement order.
            if (pendingPlacement != null) return;

            turnTimer -= Time.deltaTime;

            draftUI.UpdateTimer(turnTimer, boardConfig.draftTurnDuration);

            bool isMyTurn = (draftState.currentTurnPlayerID == localPlayerID);

            if (isMyTurn)
            {
                if (turnTimer <= 0f)
                    HandleTimeout();
            }
            else if (isBotMatch && !botTurnHandled)
            {
                // Bot places after configured delay into its turn
                float elapsed = boardConfig.draftTurnDuration - turnTimer;
                if (elapsed >= botTurnPlacementDelay)
                {
                    botTurnHandled = true;
                    HandleBotTurn();
                }
            }
            else if (!isBotMatch && !isMyTurn)
            {
                // Waiting for remote — clamp timer display at zero
                if (turnTimer <= 0f)
                    turnTimer = 0f;
            }
        }
        public void ConfirmLocalPlacement(int slotIndex, int gridX, int gridZ)
        {
            if (!IsLocalPlayerTurn()) return;
            // A refusal changes nothing: the pick stays in hand, no packet is sent.
            if (draftState.AcceptLocal(localPlayerID, slotIndex, gridX, gridZ) < 0) return;

            DraftPick[] slots = draftState.GetPlayerPicks(localPlayerID);
            SendDraftPlacement(slots[slotIndex].districtType, gridX, gridZ, false);
            ApplyPlacement(localPlayerID, slotIndex, gridX, gridZ, false);
        }

        private void HandleTimeout()
        {
            int activePlayer = draftState.currentTurnPlayerID;

            // A piece parked on a cell and waiting on Confirm is already the answer to
            // "where". Running out of time should not discard a decision the player has
            // visibly made and send the piece somewhere random instead. The pick is taken
            // from the parked placement too, not just the cell - a parked Forge belongs on
            // that cell, and placing the first pick there would be a different move than
            // the one on screen.
            // Only the local player can have one: HandleTimeout runs on the peer whose turn
            // it is, and the result is sent as a placement packet, so the two sides never
            // have to agree on this independently.
            int parkedSlot = -1, parkedX = -1, parkedZ = -1;
            if (activePlayer == localPlayerID &&
                !draftUI.TryGetPendingPlacement(out parkedSlot, out parkedX, out parkedZ))
                parkedSlot = -1;

            // DraftState decides: the parked piece if it is still legal, otherwise the lowest
            // PLAYABLE pick on a legal cell seeded from replicated state. Never water, never
            // ocean, and a pick with nowhere to go is passed over rather than forced.
            if (!draftState.ChooseTimeout(activePlayer, parkedSlot, parkedX, parkedZ,
                    out int slotIndex, out int gridX, out int gridZ))
            {
                AdvanceTurn();
                return;
            }

            DistrictType district = draftState.GetPlayerPicks(activePlayer)[slotIndex].districtType;
            SendDraftPlacement(district, gridX, gridZ, true);
            ApplyPlacement(activePlayer, slotIndex, gridX, gridZ, true);
        }

        private void HandleBotTurn()
        {
            int botPlayer = 1 - localPlayerID;
            int slotIndex = draftState.GetLowestPlayablePickIndex(botPlayer);
            if (slotIndex < 0) { AdvanceTurn(); return; }

            DistrictType district = draftState.GetPlayerPicks(botPlayer)[slotIndex].districtType;

            // The legal cell nearest the bot's own core.
            int coreX = -1, coreZ = -1;
            if (boardConfig.Data.initialPlacements != null)
            {
                for (int i = 0; i < boardConfig.Data.initialPlacements.Length; i++)
                {
                    if (boardConfig.Data.initialPlacements[i].ownerID == botPlayer)
                    {
                        coreX = boardConfig.Data.initialPlacements[i].gridX;
                        coreZ = boardConfig.Data.initialPlacements[i].gridZ;
                        break;
                    }
                }
            }

            if (!draftState.FindNearestLegalCell(district, coreX, coreZ, out int bestX, out int bestZ))
            {
                AdvanceTurn();
                return;
            }

            ApplyPlacement(botPlayer, slotIndex, bestX, bestZ, false);
        }
        private void ApplyPlacement(int playerID, int slotIndex, int gridX, int gridZ, bool wasTimeout)
        {
            DraftPlacement placement = draftState.Apply(playerID, slotIndex, gridX, gridZ, wasTimeout);
            // An accepted placement ends the held-pick cue, including timeout placements.
            SetHighlightedPick(-1);

            if (wasTimeout)
            {
                // Only disconnect for consecutive timeouts in networked non-bot matches
                if (isNetworked && !isBotMatch &&
                    draftState.consecutiveTimeouts[playerID] >= boardConfig.maxConsecutiveTimeouts)
                {
                    OnDraftDisconnect?.Invoke();
                    enabled = false;
                    return;
                }
            }

            draftUI.OnPlacementConfirmed(placement);
            RefreshHighlights();

            AdvanceTurn();
        }

        private void AdvanceTurn()
        {
            draftState.turnNumber++;
            botTurnHandled = false;

            if (draftState.IsDraftFinished())
            {
                CompleteDraft();
                return;
            }

            // A player with nothing playable is passed - no timeout, no penalty - and the
            // draft ends when neither has a playable pick.
            draftState.currentTurnPlayerID = 1 - draftState.currentTurnPlayerID;
            if (!draftState.AdvanceToNextValidTurn())
            {
                CompleteDraft();
                return;
            }
            turnTimer = boardConfig.draftTurnDuration;
            RefreshHighlights();

            draftUI.OnTurnChanged(draftState, localPlayerID);
        }

        private void CompleteDraft()
        {
            draftState.phase = DraftPhase.Complete;
            if (!isNetworked || isBotMatch) FinishDraft();
        }

        private void FinishDraft()
        {
            DestroyPlacementGrid();
            // NetworkManager outlives us and re-acks late retries if this final
            // ack is lost. No quiet-time guess can guarantee its delivery.
            if (isNetworked && !isBotMatch)
                networkManager.CompleteDraftDelivery(CreateDraftAck());

            DraftResult result = new DraftResult
            {
                placements = draftState.confirmedPlacements.ToArray()
            };

            draftUI.SweepOut();

            // Stop this component before handing off. ReceiveAll() drains the
            // shared inbound queue destructively, so if this Update() keeps
            // running alongside the lockstep core (created at OnDraftComplete)
            // whichever runs first that frame swallows the other's
            // packets -- and TickInput/Heartbeat are not handled here, so they
            // would be silently discarded until the lockstep core times out.
            enabled = false;

            OnDraftComplete?.Invoke(result);
        }

        private void ProcessIncomingPackets()
        {

            byte[][] packets = networkManager.ReceiveAll(deferTickInputs: true);
            for (int i = 0; i < packets.Length; i++)
            {
                if (packets[i] == null || packets[i].Length == 0) continue;
                lastReceiveTime = Time.time;
                peerHeardFrom = true;

                // One bad packet must never wedge the draft: log it and move on.
                string typeLabel = "unread (first byte " + packets[i][0] + ")";
                try
                {
                    PacketType type = InputSerializer.ReadPacketType(packets[i]);
                    typeLabel = type.ToString();

                    if (type == PacketType.MatchSetup || type == PacketType.MatchSetupAck)
                    {
                        HandleSetupPacket(packets[i]);
                        if (!enabled) return;
                        continue;
                    }
                    // Nothing about the draft is honoured before the map and rules are agreed.
                    bool draftPacket = type == PacketType.DraftReady || type == PacketType.DraftPlacement
                        || type == PacketType.DraftLoadout || type == PacketType.DraftAck;
                    if (draftPacket && !setupAgreement.AcceptsDraftPackets) continue;

                    switch (type)
                    {
                        case PacketType.DraftReady:
                            if (packets[i].Length != 5 ||
                                DraftSerializer.DeserializeDraftReady(packets[i]) != 1 - localPlayerID) break;
                            remoteReady = true;
                            SendDraftAck();
                            break;
                        case PacketType.DraftPlacement:
                            HandleRemotePlacement(packets[i]);
                            break;
                        case PacketType.Heartbeat:
                            break;
                        case PacketType.DraftLoadout:
                            HandleRemoteLoadout(packets[i]);
                            break;
                        case PacketType.DraftAck:
                            HandleDraftAck(packets[i]);
                            break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[DraftManager] Dropped packet " + typeLabel + " (" +
                        packets[i].Length + " bytes): " + e);
                }
                if (!enabled) return;
            }
        }

        private void HandleSetupPacket(byte[] data)
        {
            byte[] reply = setupAgreement.Receive(data);
            if (reply != null) networkManager.Send(reply);

            if (setupAgreement.Refused)
            {
                Debug.LogError("[DraftManager] Match setup refused: " + setupAgreement.Error);
                OnDraftDisconnect?.Invoke();
                enabled = false;
                return;
            }
            if (setupAgreement.Agreed && !draftHandshakeSent)
            {
                // Agreed: only now does this side announce itself and its loadout.
                draftHandshakeSent = true;
                SendDraftReady();
                SendDraftLoadout();
                localReady = true;
            }
        }

        private void SendSetupIfPending()
        {
            byte[] pending = setupAgreement.NextToSend();
            if (pending != null) networkManager.Send(pending);
        }

        private void HandleRemoteLoadout(byte[] data)
        {

            if (!DraftSerializer.TryDeserializeDraftLoadout(data, out int playerID,
                    out NodeWar.Contracts.LoadoutData loadout))
            {
                Debug.LogWarning("[DraftManager] Dropped a malformed loadout packet (" + data.Length + " bytes).");
                return;
            }
            if (playerID != 1 - localPlayerID) return;
            if (!remoteLoadoutReceived)
            {
                remoteLoadout = loadout;
                remoteLoadoutReceived = true;
            }
            SendDraftAck();
        }
        private void SendDraftLoadout()
        {
            pendingLoadout = DraftSerializer.SerializeDraftLoadout(localPlayerID, localLoadout);
            networkManager.Send(pendingLoadout);
        }

        private void HandleRemotePlacement(byte[] data)
        {
            if (data.Length != 18) return;
            DraftSerializer.DeserializeDraftPlacement(data,
                out int playerID, out int districtType, out int gridX, out int gridZ, out bool wasTimeout);

            if (playerID != 1 - localPlayerID) return;

            // Check duplicates before phase/turn/occupancy: a valid retry may
            // arrive after advancing the turn or completing the entire draft.
            foreach (DraftPlacement placed in draftState.confirmedPlacements)
            {
                if (placed.playerID == playerID && (int)placed.districtType == districtType &&
                    placed.gridX == gridX && placed.gridZ == gridZ && placed.wasTimeout == wasTimeout)
                {
                    SendDraftAck();
                    return;
                }
            }
            // Early arrivals during reveal will be retried by their sender.
            if (draftState.phase != DraftPhase.ActiveDraft) return;
            if (playerID != draftState.currentTurnPlayerID) return;

            // The same legality as every other path: a held pick of that type, and a cell
            // PlacementLegality allows for it. A packet that fails either is dropped whole -
            // no pick is spent, nothing is occupied - and its sender, never acked, resends.
            int slotIndex = draftState.AcceptReceived(playerID, (DistrictType)districtType, gridX, gridZ);
            if (slotIndex < 0) return;

            ApplyPlacement(playerID, slotIndex, gridX, gridZ, wasTimeout);
            SendDraftAck();
        }

        private void SendDraftReady()
        {
            pendingReady = DraftSerializer.SerializeDraftReady(localPlayerID);
            networkManager.Send(pendingReady);
        }

        private void SendDraftPlacement(DistrictType district, int gridX, int gridZ, bool wasTimeout)
        {
            if (!isNetworked || isBotMatch) return;
            pendingPlacement = DraftSerializer.SerializeDraftPlacement(
                localPlayerID, (int)district, gridX, gridZ, wasTimeout);
            pendingPlacementCount = draftState.confirmedPlacements.Count + 1;
            networkManager.Send(pendingPlacement);
        }

        private byte[] CreateDraftAck()
        {
            return InputSerializer.SerializeDraftAck(remoteReady, remoteLoadoutReceived,
                draftState.confirmedPlacements.Count);
        }

        private void SendDraftAck()
        {
            networkManager.Send(CreateDraftAck());
        }

        private void HandleDraftAck(byte[] data)
        {
            if (!InputSerializer.TryDeserializeDraftAck(data, out bool ready, out bool loadout,
                    out int count)) return;
            if (count > draftState.confirmedPlacements.Count) return;
            if (ready) pendingReady = null;
            if (loadout) pendingLoadout = null;
            if (pendingPlacement != null && count >= pendingPlacementCount)
            {
                pendingPlacement = null;
                // Both presenters rebuild card interactivity on turn changes.
                // Refresh when delivery releases a consecutive local turn.
                if (draftState.phase == DraftPhase.ActiveDraft)
                    draftUI.OnTurnChanged(draftState, localPlayerID);
            }
        }

        private void ResendIfNeeded()
        {
            if (Time.time - lastResendTime < RESEND_INTERVAL) return;
            SendSetupIfPending();
            if (pendingReady != null) networkManager.Send(pendingReady);
            if (pendingLoadout != null) networkManager.Send(pendingLoadout);
            if (pendingPlacement != null) networkManager.Send(pendingPlacement);
            lastResendTime = Time.time;
        }

        private void SendHeartbeatIfNeeded()
        {
            if (Time.time - lastHeartbeatTime < heartbeatInterval) return;
            networkManager.Send(InputSerializer.SerializeHeartbeat());
            lastHeartbeatTime = Time.time;
        }

        private bool CheckDisconnect()
        {
            // A peer still loading the Gameplay scene has not sent anything yet, and
            // the clock started at Initialize. Give it the longer first-contact
            // window, but not forever: one that never arrives still ends the draft.
            float timeout = (draftState.phase == DraftPhase.WaitingForReady && !peerHeardFrom)
                ? firstContactTimeout
                : disconnectTimeout;

            if (Time.time - lastReceiveTime > timeout)
            {
                Debug.LogError("[DraftManager] Opponent disconnected during draft.");
                OnDraftDisconnect?.Invoke();
                enabled = false;
                return true;
            }
            return false;
        }

        private void SpawnPlacementGrid()
        {
            RefreshHighlights();
        }
        public void SetHighlightedPick(int slotIndex)
        {
            highlightedPick = slotIndex;
            RefreshHighlights();
        }

        private void RefreshHighlights()
        {
            if (draftState == null) return;
            DraftPick[] picks = draftState.GetPlayerPicks(localPlayerID);
            bool hasPick = IsLocalPlayerTurn() && picks != null && highlightedPick >= 0 &&
                highlightedPick < picks.Length && draftState.IsPlayable(picks[highlightedPick]);
            terrainView.ShowDraft(draftState.confirmedPlacements.ToArray(), hasPick,
                hasPick ? picks[highlightedPick].districtType : DistrictType.None);
        }

        private void OnDestroy()
        {
            // Disconnects and scene teardown can skip normal draft completion.
            DestroyPlacementGrid();
        }

        private void DestroyPlacementGrid()
        {
            SetHighlightedPick(-1);
        }

        private DraftPick[] BuildPlayerPicks(int playerID)
        {
            List<DraftPick> slots = new List<DraftPick>();

            DistrictType[] baseNodes = (playerID == 0)
                ? draftState.board.baseDraftDistrictsP0
                : draftState.board.baseDraftDistrictsP1;

            bool bot = isBotMatch && playerID != localPlayerID;
            if (!bot)
            {
                // Resolve the human's own mode before considering any map grants.
                var pool = NodeWar.Lobby.LoadoutMatchSetup.DistrictPool(GetLoadoutForPlayer(playerID), baseNodes);
                for (int i = 0; i < pool.Length; i++)
                    slots.Add(new DraftPick { districtType = pool[i].DistrictType,
                        isConsumed = false, isFromLoadout = pool[i].IsFromLoadout });
                return slots.ToArray();
            }

            // Configured bots retain their legacy base pool independently of the human's mode.
            if (baseNodes != null)
                for (int i = 0; i < baseNodes.Length; i++)
                    if (baseNodes[i] != DistrictType.None)
                        slots.Add(new DraftPick { districtType = baseNodes[i],
                            isConsumed = false, isFromLoadout = false });
            // Add the bot's configured loadout nodes.
            if (boardConfig.botLoadoutDistricts != null)
            {
                for (int i = 0; i < boardConfig.botLoadoutDistricts.Length; i++)
                {
                    if (boardConfig.botLoadoutDistricts[i].districtType == DistrictType.None) continue;
                    slots.Add(new DraftPick
                    {
                        districtType = boardConfig.botLoadoutDistricts[i].districtType,
                        isConsumed = false,
                        isFromLoadout = true
                    });
                }
            }
            return slots.ToArray();
        }

        private NodeWar.Contracts.LoadoutData GetLoadoutForPlayer(int playerID)
        {
            if (playerID == localPlayerID)
                return localLoadout;
            else
                return remoteLoadout;
        }

        public bool IsLocalPlayerTurn()
        {
            return draftState.phase == DraftPhase.ActiveDraft && pendingPlacement == null &&
                   draftState.currentTurnPlayerID == localPlayerID;
        }

        public Vector3 GridToWorld(int gridX, int gridZ)
        {
            return new Vector3(
                gridX * boardConfig.nodeScale,
                0f,
                gridZ * boardConfig.nodeScale);
        }
        public bool WorldToGrid(Vector3 worldPos, out int gridX, out int gridZ)
        {
            gridX = Mathf.RoundToInt(worldPos.x / boardConfig.nodeScale);
            gridZ = Mathf.RoundToInt(worldPos.z / boardConfig.nodeScale);

            return gridX >= 0 && gridX < boardConfig.Data.gridCols &&
                   gridZ >= 0 && gridZ < boardConfig.Data.gridRows;
        }

        public float NodeScale => boardConfig.nodeScale;
        public NodeWar.Contracts.LoadoutData GetRemoteLoadout() => remoteLoadout;
        public NodeWar.Contracts.LoadoutData GetLocalLoadout() => localLoadout;
    }
}
