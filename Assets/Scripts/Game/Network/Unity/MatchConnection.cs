using UnityEngine;
using NodeWar.Network;
using NodeWar.Lobby;
using NodeWar.Contracts;

namespace NodeWar.Network
{
    /// <summary>
    /// Persists across scenes via DontDestroyOnLoad.
    /// Created by LobbyUI on connection established or local play selected.
    /// Read by GameManager.Awake() in the Gameplay scene.
    /// Destroyed on match end when returning to lobby.
    /// </summary>
    public class MatchConnection : MonoBehaviour
    {
        public NetworkManager networkManager;
        public int localPlayerID;
        public bool isNetworked;
        public bool isBotMatch;
        // Watching rather than playing: the camera takes a side-on view and can
        // be rotated. Nothing in the lobby sets this yet.
        public bool isSpectator;
        public LoadoutData loadout;

        // A match the server created through the ranked queue. Its log must
        // carry the server's match ID and both player IDs in the record's order
        // (slot 0 hosts as simulation player 0), or the referee refuses it.
        public bool isRanked;
        public string matchId;
        public string[] playerIds;

        private static MatchConnection instance;
        public static MatchConnection Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Shuts down networking and destroys the persistent object.
        /// Called when returning to lobby after match end or disconnect.
        /// </summary>
        public void Shutdown()
        {
            if (networkManager != null)
            {
                networkManager.Shutdown();
                networkManager = null;
            }

            instance = null;
            Destroy(gameObject);
        }
    }
}
