using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace NodeWar.Lobby
{
    public class ProfilePanel : LobbyPanel
    {
        [Header("Username (top-left)")]
        [SerializeField] private TextMeshProUGUI usernameText;
        [SerializeField] private Button renameButton;

        [Header("Stat Boxes (2 columns x 3 rows)")]
        [SerializeField] private TextMeshProUGUI stat0Label;
        [SerializeField] private TextMeshProUGUI stat0Value;
        [SerializeField] private TextMeshProUGUI stat1Label;
        [SerializeField] private TextMeshProUGUI stat1Value;
        [SerializeField] private TextMeshProUGUI stat2Label;
        [SerializeField] private TextMeshProUGUI stat2Value;
        [SerializeField] private TextMeshProUGUI stat3Label;
        [SerializeField] private TextMeshProUGUI stat3Value;
        [SerializeField] private TextMeshProUGUI stat4Label;
        [SerializeField] private TextMeshProUGUI stat4Value;
        [SerializeField] private TextMeshProUGUI stat5Label;
        [SerializeField] private TextMeshProUGUI stat5Value;

        [Header("Trophy Bar (right side, vertical)")]
        [SerializeField] private TrophyBarDisplay trophyBarDisplay;

        [Header("Rename Modal")]
        [SerializeField] private RenameModal renameModal;

        [Header("Navigation")]
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (renameButton != null)
                renameButton.onClick.AddListener(OnRenameClicked);
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            SetStatText(stat0Label, "Matches:");
            SetStatText(stat1Label, "Wins:");
            SetStatText(stat2Label, "Losses:");
            SetStatText(stat3Label, "Win Rate:");
            SetStatText(stat4Label, "Streak:");
            SetStatText(stat5Label, "Best:");
        }

        public override void OnShow()
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            PlayerProfile profile = Profile;
            if (profile == null) return;

            usernameText.text = profile.Username;

            trophyBarDisplay.Setup(profile.Trophies);
            SetStatText(stat0Value, "--");
            SetStatText(stat1Value, "--");
            SetStatText(stat2Value, "--");
            SetStatText(stat3Value, "--");
            SetStatText(stat4Value, "--");
            SetStatText(stat5Value, "--");
        }

        private static void SetStatText(TextMeshProUGUI text, string label)
        {
            if (text != null) text.text = label;
        }

        private void OnRenameClicked()
        {
            if (renameModal != null)
                renameModal.Open(Profile, OnRenameComplete);
        }

        private void OnRenameComplete(string newName)
        {
            Profile.SetUsername(newName);
            RefreshAll();
        }

        private void OnBackClicked()
        {
            lobbyManager.ShowPanel(PanelType.Homepage);
        }

        private void OnDestroy()
        {
            if (renameButton != null) renameButton.onClick.RemoveAllListeners();
            if (backButton != null) backButton.onClick.RemoveAllListeners();
        }
    }
}
