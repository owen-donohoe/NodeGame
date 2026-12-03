using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NodeWar.Simulation;

namespace NodeWar.UI
{
    public class GameOverPanel : MonoBehaviour
    {
        [Header("References (assign in prefab)")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI infoText;
        [SerializeField] private Button returnButton;

        public System.Action OnReturnToLobby;

        private void Awake()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (returnButton != null)
                returnButton.onClick.AddListener(HandleReturnClicked);
        }
        public void ShowResult(SimulationState state, int viewerPID, int breachThreshold)
        {
            bool won = state.winnerID == viewerPID;

            // Green for a win, plain white for a loss. Not red: red is
            // player 1's colour on every other surface in the match.
            Color titleColor = won ? new Color(0.30f, 0.63f, 0.25f) : Color.white;

            Show(won ? "VICTORY" : "DEFEAT", titleColor, Tally(state, viewerPID, breachThreshold));
        }

        // The opponent left. Can happen mid-match, so the tally still stands.
        public void ShowDisconnected(SimulationState state, int viewerPID, int breachThreshold)
        {
            Show("DISCONNECTED", new Color(1f, 0.8f, 0.2f),
                 "Opponent has disconnected." + NewLine + Tally(state, viewerPID, breachThreshold));
        }

        private const string NewLine = "\n";
        private static string Tally(SimulationState state, int viewerPID, int breachThreshold)
        {
            int other = viewerPID == 0 ? 1 : 0;
            int seconds = state.tickCount / 10;

            return "You  " + state.players[viewerPID].breachCount + " / " + breachThreshold + NewLine +
                   "Opponent  " + state.players[other].breachCount + " / " + breachThreshold + NewLine +
                   "Match length " + (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }
        public void Show(string title, Color titleColor, string info)
        {
            if (panelRoot != null)
                panelRoot.SetActive(true);

            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = titleColor;
            }

            if (infoText != null)
                infoText.text = info;
        }

        public void Hide()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        private void HandleReturnClicked()
        {
            OnReturnToLobby?.Invoke();
        }

        private void OnDestroy()
        {
            if (returnButton != null)
                returnButton.onClick.RemoveAllListeners();
        }
    }
}