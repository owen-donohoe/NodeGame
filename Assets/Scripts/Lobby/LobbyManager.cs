using NodeWar.Contracts;
using UnityEngine;
using NodeWar.Core;
using NodeWar.Network;

namespace NodeWar.Lobby
{
    public enum PanelType
    {
        Homepage,
        GameMode,
        Profile,
        Shop,
        GroupSelection
    }

    public class LobbyManager : MonoBehaviour
    {
        // Keep serialized legacy references while both scene-selected UI stacks exist.
        [Header("Panels")]
        [SerializeField] private HomepagePanel homepagePanel;
        [SerializeField] private LobbyPanel gameModePanel;
        [SerializeField] private LobbyPanel profilePanel;
        [SerializeField] private LobbyPanel shopPanel;
        [SerializeField] private LobbyPanel groupSelectionPanel;

        [Header("PlayerProfile Prefab (spawns if none exists)")]
        [SerializeField] private GameObject playerProfilePrefab;

        [Header("Modals")]
        [SerializeField] private NetworkingModal networkingModal;

        [Header("UI Toolkit migration")]
        [Tooltip("Select the UI Toolkit lobby or the legacy uGUI panels.")]
        [SerializeField] private bool useUIToolkitLobby;

        [Tooltip("Root object carrying the UIDocument and LobbyUIController. " +
                 "Created by Tools > Node War > Set Up UI Toolkit Lobby.")]
        [SerializeField] private GameObject uiToolkitLobbyRoot;

        private LobbyPanel currentPanel;
        private PlayerProfile profile;
        internal PlayerProfile Profile => profile;

        public GameMode SelectedMode
        {
            get
            {
                if (profile != null)
                    return profile.SelectedGameMode;
                return GameMode.Bot;
            }
        }

        private void Awake()
        {
            Application.runInBackground = true;

            if (MatchConnection.Instance != null)
                MatchConnection.Instance.Shutdown();

            EnsurePlayerProfile();
            profile = PlayerProfile.Instance;
            if (profile == null)
                throw new System.InvalidOperationException("Lobby requires a PlayerProfile after bootstrap.");
            NodeWar.Backend.BackendServices.Bind(new LocalBuildIdentitySource(), profile);
            NodeWar.View.WaterQuality.Bind(profile);
        }

        private void Start()
        {
            RegisterPanel(homepagePanel);
            RegisterPanel(gameModePanel);
            RegisterPanel(profilePanel);
            RegisterPanel(shopPanel);
            RegisterPanel(groupSelectionPanel);

            ApplyUIStackChoice();

            if (!useUIToolkitLobby)
                ShowPanel(PanelType.Homepage);
        }

        private void ApplyUIStackChoice()
        {
            if (uiToolkitLobbyRoot != null)
            {
                uiToolkitLobbyRoot.SetActive(useUIToolkitLobby);
            }
            else if (useUIToolkitLobby)
            {
                Debug.LogWarning("[LobbyManager] useUIToolkitLobby is on but no " +
                                 "uiToolkitLobbyRoot is assigned. Falling back to the " +
                                 "uGUI lobby. Run Tools > Node War > Set Up UI Toolkit Lobby.");
                useUIToolkitLobby = false;
            }

            if (!useUIToolkitLobby) return;

            if (currentPanel != null)
            {
                currentPanel.OnHide();
                currentPanel.gameObject.SetActive(false);
                currentPanel = null;
            }
        }

        private void EnsurePlayerProfile()
        {
            if (PlayerProfile.Instance != null) return;

            if (playerProfilePrefab != null)
            {
                Instantiate(playerProfilePrefab);
            }
            else
            {
                GameObject go = new GameObject("PlayerProfile");
                go.AddComponent<PlayerProfile>();
            }
        }

        private void RegisterPanel(LobbyPanel panel)
        {
            if (panel == null) return;
            panel.SetManager(this);
            panel.gameObject.SetActive(false);
        }

        public void ShowPanel(PanelType type)
        {
            LobbyPanel target = GetPanel(type);
            if (target == null)
            {
                Debug.LogWarning("[LobbyManager] Panel not assigned: " + type);
                return;
            }

            if (currentPanel != null)
            {
                currentPanel.OnHide();
                currentPanel.gameObject.SetActive(false);
            }

            currentPanel = target;
            currentPanel.gameObject.SetActive(true);
            currentPanel.OnShow();
        }

        public void SetGameMode(GameMode mode)
        {
            if (mode == GameMode.Locked) return;

            profile.SelectedGameMode = mode;
        }

        public void LaunchMatch()
        {
            GameMode mode = SelectedMode;

            switch (mode)
            {
                case GameMode.Bot:
                    LaunchLocalMatch(true);
                    break;
                case GameMode.Testing:
                    LaunchLocalMatch(false);
                    break;
                case GameMode.OneVsOne:
                    LaunchOnlineMatch();
                    break;
            }
        }

        private void LaunchLocalMatch(bool bot)
        {
            GameObject mcGO = new GameObject("MatchConnection");
            MatchConnection mc = mcGO.AddComponent<MatchConnection>();
            mc.isNetworked = false;
            mc.isBotMatch = bot;
            mc.localPlayerID = 0;
            mc.networkManager = null;

            mc.loadout = LoadoutTypes.WithEquipment(profile.Loadout,
                NodeWar.Backend.BackendServices.LastKnownState);

            NodeWar.UI.SceneTransition.Load("Gameplay");
        }

        private void LaunchOnlineMatch()
        {
            if (networkingModal != null)
                networkingModal.Open();
            else
                Debug.LogWarning("[LobbyManager] NetworkingModal not assigned.");
        }

        private LobbyPanel GetPanel(PanelType type)
        {
            switch (type)
            {
                case PanelType.Homepage: return homepagePanel;
                case PanelType.GameMode: return gameModePanel;
                case PanelType.Profile: return profilePanel;
                case PanelType.Shop: return shopPanel;
                case PanelType.GroupSelection: return groupSelectionPanel;
                default: return null;
            }
        }
    }
}
