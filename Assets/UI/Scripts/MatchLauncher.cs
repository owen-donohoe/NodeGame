using System;
using UnityEngine;
using NodeWar.Core;
using NodeWar.Network;
using NodeWar.Contracts;

namespace NodeWar.Lobby
{
    /// <summary>Owns frozen launch choices, connection handshakes and their deadlines.</summary>
    public partial class MatchLauncher
    {
        // Unrated queues share rendezvous, but never submit ranked gameplay reports.
        public bool RatedMatch { get; set; } = true;
        public enum Phase
        {
            Idle,
            CreatingRoom,       // relay allocation / auth in flight
            WaitingForOpponent, // host is up, code is known, nobody has joined
            Connecting,         // client is handshaking
            Connected,          // about to load Gameplay
            Failed
        }

        private const float RelaySetupTimeout = 12f;

        private const float HandshakeTimeout = 30f;

        private const float HandshakeRetryInterval = 0.3f;

        public Phase CurrentPhase { get; private set; }
        public string JoinCode { get; private set; }

        /// <summary>What went wrong. Empty unless CurrentPhase is Failed.</summary>
        public string FailureMessage { get; private set; }

        /// <summary>What the player can do about it. Never empty when FailureMessage is not.</summary>
        public string FailureRecovery { get; private set; }

        /// <summary>Raised whenever anything above changes, so the UI can redraw.</summary>
        public event Action Changed;

        private readonly LoadoutCatalog catalog;
        private readonly Action<string> loadScene;
        private LoadoutData frozenLoadout;
        private NodeWar.Backend.PlayerState launchState;
        private int preparationVersion;
        private string launchPlayerId;

        internal MatchLauncher(LoadoutCatalog catalog, Action<string> loadScene)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.loadScene = loadScene ?? throw new ArgumentNullException(nameof(loadScene));
        }

        /// <summary>Refresh rank before queue/connection, sanitize and freeze only the local deck.</summary>
        public async System.Threading.Tasks.Task<bool> PrepareAsync(bool ranked)
        {
            int version = ++preparationVersion;
            NodeWar.Backend.PlayerState state = null;
            string playerId = NodeWar.Backend.BackendServices.Account.Current?.PlayerId;
            try
            {
                state = await NodeWar.Backend.BackendServices.PlayerState.GetAsync();
            }
            catch (Exception)
            {
                // Offline/private play has an explicit low-arena fallback.
            }
            if (version != preparationVersion) return false;
            if (playerId != null && playerId != NodeWar.Backend.BackendServices.Account.Current?.PlayerId)
            {
                Fail("Account changed.", "Try starting the match again.");
                return false;
            }
            if (ranked && state?.Rank == null)
            {
                Fail("Couldn't confirm your arena.", "Reconnect and try again.");
                return false;
            }
            // Missing rank is always low mode, never a speculative high snapshot.
            launchPlayerId = NodeWar.Backend.BackendServices.Account.Current?.PlayerId;
            launchState = state?.Rank == null ? null : new NodeWar.Backend.PlayerState
            {
                Rank = new NodeWar.Backend.RankRecord
                {
                    Arena = state.Rank.Arena,
                    HighestArena = state.Rank.HighestArena,
                    RR = state.Rank.RR
                },
                Inventory = state.Inventory
            };
            LoadoutData choices = catalog.CurrentLoadout(launchState).ToLoadout();
            int arena = LoadoutRules.ArenaOrFallback(launchState?.Rank);
            if (!LoadoutRules.IsComplete(choices, arena, launchState))
            {
                Fail("Fill your loadout", "Open the Workshop and equip your available items.");
                return false;
            }
            if (launchState?.Rank != null) catalog.Profile?.SetLoadout(choices);
            frozenLoadout = LoadoutTypes.WithEquipment(choices, launchState);
            return true;
        }

        private bool RecheckLoadout()
        {
            if (launchPlayerId != NodeWar.Backend.BackendServices.Account.Current?.PlayerId)
            {
                Cleanup();
                Fail("Account changed.", "Try starting the match again.");
                return false;
            }
            int arena = LoadoutRules.ArenaOrFallback(launchState?.Rank);
            if (LoadoutRules.IsComplete(catalog.CurrentLoadout(launchState).ToLoadout(), arena, launchState))
                return true;
            Cleanup();
            Fail("Fill your loadout", "Open the Workshop and equip your available items.");
            return false;
        }

        public async System.Threading.Tasks.Task<bool> LaunchLocalAsync(bool bot)
        {
            if (!await PrepareAsync(false) || !RecheckLoadout()) return false;
            GameObject matchGO = new GameObject("MatchConnection");
            MatchConnection match = matchGO.AddComponent<MatchConnection>();
            match.isNetworked = false;
            match.isBotMatch = bot;
            match.localPlayerID = 0;
            match.loadout = frozenLoadout;
            loadScene("Gameplay");
            return true;
        }

        private NetworkManager networkManager;
        private GameObject networkManagerGO;
        private int localPlayerID;
        private bool useLan;

        private float phaseEnterTime;
        private float handshakeRetryTimer;

        // Ranked matches have deadlines everywhere, because nobody is reading a
        // code out to a friend: a silent peer is a failed rendezvous, and the
        // ranked flow re-queues. Private play keeps the open-ended host wait.
        private const float NoDeadline = -1f;
        private float waitForOpponentTimeout = NoDeadline;
        private float handshakeTimeout = HandshakeTimeout;

        private string rankedMatchId;
        private string[] rankedPlayerIds;

        public void HostRelay()
        {
            ResetPrivateLobby();
            SetRanked(null, null, NoDeadline, HandshakeTimeout);
            BeginHost(false, null);
        }

        /// <summary>Record slot zero hosts because the referee requires simulation and record slot order to agree.</summary>
        public void HostRanked(string matchId, string[] playerIds, float waitForOpponentSeconds,
                               float handshakeSeconds)
        {
            SetRanked(matchId, playerIds, waitForOpponentSeconds, handshakeSeconds);
            BeginHost(false, null);
        }

        /// <summary>Joins a ranked match's room as simulation player 1 (record slot 1).</summary>
        public void JoinRanked(string matchId, string[] playerIds, string joinCode, float handshakeSeconds)
        {
            SetRanked(matchId, playerIds, NoDeadline, handshakeSeconds);
            string code = (joinCode ?? "").Trim();
            if (code.Length == 0)
            {
                Fail("The host published no room code.", "Finding a new match.");
                return;
            }
            BeginJoin(false, code.ToUpperInvariant());
        }

        private void SetRanked(string matchId, string[] playerIds, float waitSeconds, float handshakeSeconds)
        {
            rankedMatchId = matchId;
            rankedPlayerIds = playerIds != null ? (string[])playerIds.Clone() : null;
            waitForOpponentTimeout = waitSeconds;
            handshakeTimeout = handshakeSeconds;
        }

        public void HostLan()
        {
            SetRanked(null, null, NoDeadline, HandshakeTimeout);
            BeginHost(true, null);
        }

        /// <summary>Accepts case-insensitive Relay codes.</summary>
        public void JoinRelay(string joinCode)
        {
            ResetPrivateLobby();
            string code = (joinCode ?? "").Trim();

            if (code.Length == 0)
            {
                Fail("No join code entered.", "Ask the host for their code and type it above.");
                return;
            }

            SetRanked(null, null, NoDeadline, HandshakeTimeout);
            BeginJoin(false, code.ToUpperInvariant());
        }

        public void JoinLan(string address)
        {
            SetRanked(null, null, NoDeadline, HandshakeTimeout);
            string ip = (address ?? "").Trim();

            if (ip.Length == 0)
            {
                Fail("No address entered.", "Type the host's local IP address above.");
                return;
            }

            BeginJoin(true, ip);
        }

        public void Cancel()
        {
            preparationVersion++;
            LeavePrivateLobby();
            Cleanup();
            CurrentPhase = Phase.Idle;
            JoinCode = null;
            ClearFailure();
            Notify();
        }

        private async void BeginHost(bool lan, string _)
        {
            Cleanup();
            ClearFailure();

            EnterPhase(Phase.CreatingRoom);
            if (!await PrepareAsync(rankedMatchId != null)) return;

            useLan = lan;
            localPlayerID = 0;
            CreateNetworkManager();

            if (lan)
            {
                try { networkManager.StartAsHost(); }
                catch (Exception e)
                {
                    Cleanup(); Fail("Couldn't host a LAN room.", "Close any other local room and retry. (" + e.GetType().Name + ")"); return;
                }
                JoinCode = NetworkManager.GetLocalIPAddress();
                EnterPhase(Phase.WaitingForOpponent);
            }
            else
            {
                var setup = networkManager.StartAsRelayHost();
                JoinCode = null;
                EnterPhase(Phase.CreatingRoom);
                await ObserveRelaySetup(networkManager, setup);
            }
        }

        private async void BeginJoin(bool lan, string address)
        {
            Cleanup();
            ClearFailure();

            EnterPhase(Phase.CreatingRoom);
            if (!await PrepareAsync(rankedMatchId != null)) return;

            useLan = lan;
            localPlayerID = 1;
            CreateNetworkManager();

            if (lan)
            {
                try
                {
                    networkManager.StartAsClient(address);
                }
                catch (Exception e)
                {
                    Cleanup();
                    Fail("That is not a valid IP address.",
                         "Check the host's address and try again. (" + e.GetType().Name + ")");
                    return;
                }

                JoinCode = address;
                handshakeRetryTimer = HandshakeRetryInterval; // send one immediately
                EnterPhase(Phase.Connecting);
            }
            else
            {
                var setup = networkManager.StartAsRelayClient(address);
                JoinCode = address;
                EnterPhase(Phase.CreatingRoom);
                await ObserveRelaySetup(networkManager, setup);
            }
        }

        public void Update()
        {
            PumpPrivateLobby();
            switch (CurrentPhase)
            {
                case Phase.CreatingRoom:
                    UpdateCreatingRoom();
                    break;
                case Phase.WaitingForOpponent:
                    UpdateWaitingForOpponent();
                    break;
                case Phase.Connecting:
                    UpdateConnecting();
                    break;
            }
        }

        private void UpdateCreatingRoom()
        {
            if (networkManager == null) return;

            if (networkManager.RelayReady)
            {
                if (networkManager.IsHost)
                {
                    JoinCode = networkManager.JoinCode;
                    EnterPhase(Phase.WaitingForOpponent);
                }
                else
                {
                    handshakeRetryTimer = HandshakeRetryInterval;
                    EnterPhase(Phase.Connecting);
                }
                return;
            }

            if (Time.time - phaseEnterTime <= RelaySetupTimeout) return;

            Cleanup();
            FailRelaySetup();
        }

        private async System.Threading.Tasks.Task ObserveRelaySetup(NetworkManager manager,
            System.Threading.Tasks.Task<bool> setup)
        {
            bool ok = await setup;
            if (ok || manager != networkManager || CurrentPhase != Phase.CreatingRoom) return;
            Cleanup();
            FailRelaySetup();
        }

        private void FailRelaySetup()
        {
            if (localPlayerID == 0)
            {
                Fail("Couldn't create a room.",
                     "Check your internet connection, then try hosting again. " +
                     "You can also use a local network match if you are on the same Wi-Fi.");
            }
            else
            {
                Fail("Couldn't join that room.",
                     "The code may be wrong or expired. Check it with the host and try again.");
            }
        }

        private void UpdateWaitingForOpponent()
        {
            if (networkManager == null) return;

            byte[][] packets = networkManager.ReceiveAll();

            for (int i = 0; i < packets.Length; i++)
            {
                if (ReceivePrivateLobby(packets[i]))
                {
                    if (networkManager == null) return;
                    continue;
                }
                if (InputSerializer.ReadPacketType(packets[i]) != PacketType.Handshake) continue;

                BuildIdentity self = LocalBuildIdentity.Current;

                // A handshake this build cannot read comes from a build before
                // versioning (a single byte), so it is older by definition.
                HandshakeVerdict verdict = InputSerializer.TryDeserializeHandshake(packets[i], out BuildIdentity peer)
                    ? InputSerializer.Compare(self, peer)
                    : HandshakeVerdict.PeerOlder;

                if (privateLobbyActive && verdict == HandshakeVerdict.Compatible)
                {
                    if (!privatePeerCompatible) { privatePeerCompatible = true; Notify(); }
                    continue; // Start releases the existing handshake.
                }

                // Repeat unreliable replies so a dropped packet does not strand the client.
                byte[] reply = verdict == HandshakeVerdict.Compatible
                    ? InputSerializer.SerializeHandshakeAck(self)
                    : InputSerializer.SerializeHandshakeReject(self);
                networkManager.Send(reply);
                networkManager.Send(reply);
                networkManager.Send(reply);

                if (verdict == HandshakeVerdict.Compatible)
                    Succeed();
                else
                    FailIncompatible(verdict);
                return;
            }

            if (waitForOpponentTimeout < 0f || Time.time - phaseEnterTime <= waitForOpponentTimeout) return;

            Cleanup();
            Fail("Your opponent didn't connect.", "Finding a new match.");
        }

        private void UpdateConnecting()
        {
            if (networkManager == null) return;

            // On LAN the socket is usable immediately. On relay the transport
            // has to come up first, and sending before then would be dropped.
            bool transportReady = useLan || networkManager.IsConnected;

            if (transportReady)
            {
                handshakeRetryTimer += Time.deltaTime;

                if (handshakeRetryTimer >= HandshakeRetryInterval)
                {
                    networkManager.Send(InputSerializer.SerializeHandshake(LocalBuildIdentity.Current));
                    handshakeRetryTimer = 0f;
                }
            }

            byte[][] packets = networkManager.ReceiveAll();

            for (int i = 0; i < packets.Length; i++)
            {
                if (ReceivePrivateLobby(packets[i]))
                {
                    if (networkManager == null) return;
                    continue;
                }
                PacketType type = InputSerializer.ReadPacketType(packets[i]);
                if (type != PacketType.HandshakeAck && type != PacketType.HandshakeReject) continue;

                // Checked here as well as on the host: a host from before
                // versioning acks anything, with a single byte this cannot read.
                bool readable = type == PacketType.HandshakeAck
                    ? InputSerializer.TryDeserializeHandshakeAck(packets[i], out BuildIdentity peer)
                    : InputSerializer.TryDeserializeHandshakeReject(packets[i], out peer);
                HandshakeVerdict verdict = readable
                    ? InputSerializer.Compare(LocalBuildIdentity.Current, peer)
                    : HandshakeVerdict.PeerOlder;

                if (type == PacketType.HandshakeAck && verdict == HandshakeVerdict.Compatible)
                {
                    Succeed();
                    return;
                }

                // A reject from a host whose identity matches ours cannot come
                // from this build; call it a data mismatch rather than succeed.
                FailIncompatible(verdict == HandshakeVerdict.Compatible ? HandshakeVerdict.ContentMismatch : verdict);
                return;
            }

            if (privateLobbyActive || Time.time - phaseEnterTime <= handshakeTimeout) return;

            Cleanup();
            Fail("The host didn't answer.",
                 "Make sure they still have the room open, then try the code again.");
        }

        private void Succeed()
        {
            if (PrivateLobby != null) localPlayerID = PrivateLobby.SeatOf(privateLocalId);
            if (!RecheckLoadout()) return;
            CurrentPhase = Phase.Connected;
            Notify();

            GameObject matchGO = new GameObject("MatchConnection");
            MatchConnection match = matchGO.AddComponent<MatchConnection>();
            match.isNetworked = true;
            match.isBotMatch = false;
            match.localPlayerID = localPlayerID;
            match.networkManager = networkManager;
            match.isRanked = rankedMatchId != null && RatedMatch;
            match.matchId = rankedMatchId;
            match.playerIds = rankedPlayerIds;

            match.loadout = frozenLoadout;

            // MatchConnection owns the NetworkManager from here, and is
            // DontDestroyOnLoad, so parenting is what carries the socket across
            // the scene load.
            networkManagerGO.transform.SetParent(matchGO.transform);

            networkManager = null;
            networkManagerGO = null;

            loadScene("Gameplay");
        }

        private void CreateNetworkManager()
        {
            networkManagerGO = new GameObject("NetworkManager");
            networkManager = networkManagerGO.AddComponent<NetworkManager>();
            networkManager.UseServices(new NodeWar.Backend.NetworkServicesAdapter());
        }

        private void EnterPhase(Phase phase)
        {
            CurrentPhase = phase;
            phaseEnterTime = Time.time;
            Notify();
        }

        private void Fail(string message, string recovery)
        {
            CurrentPhase = Phase.Failed;
            FailureMessage = message;
            FailureRecovery = recovery;
            Notify();
        }

        private void FailIncompatible(HandshakeVerdict verdict)
        {
            Cleanup();
            switch (verdict)
            {
                case HandshakeVerdict.PeerOlder:
                    Fail("Your opponent is on an older version of Node War.",
                         "They need to update before you can play.");
                    break;
                case HandshakeVerdict.PeerNewer:
                    Fail("Your opponent is on a newer version of Node War.",
                         "Update the game, then try again.");
                    break;
                default:
                    Fail("Your opponent's game data doesn't match yours.",
                         "Both players need the same build.");
                    break;
            }
        }

        private void ClearFailure()
        {
            FailureMessage = null;
            FailureRecovery = null;
        }

        private void Cleanup()
        {
            if (networkManager != null)
            {
                networkManager.Shutdown();
                networkManager = null;
            }

            if (networkManagerGO != null)
            {
                UnityEngine.Object.Destroy(networkManagerGO);
                networkManagerGO = null;
            }
        }

        /// <summary>Called when the owning UI goes away, so a socket is never orphaned.</summary>
        public void Dispose()
        {
            preparationVersion++;
            LeavePrivateLobby();
            Cleanup();
            CurrentPhase = Phase.Idle;
        }

        private void Notify()
        {
            if (Changed != null) Changed();
        }
    }
}
