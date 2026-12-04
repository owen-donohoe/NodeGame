using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NodeWar.Simulation;

namespace NodeWar.UI
{
    public class EquipEntryDisplay : MonoBehaviour
    {
        [Header("References (assign in prefab)")]
        [SerializeField] private TextMeshProUGUI villagerLabel;
        [SerializeField] private Button equipButton;
        [SerializeField] private Image buttonImage;

        private SimulationState simState;
        private InputBuffer inputBuffer;
        private int villagerID;
        private int controlledPID;
        private SuitType suit;
        private SuitStats suitStats;
        private bool initialized = false;

        private static readonly Color affordColor = new Color(0.20f, 0.25f, 0.35f, 1f);
        private static readonly Color cantAffordColor = new Color(0.18f, 0.18f, 0.18f, 1f);

        public bool Initialize(SimulationState state, InputBuffer buffer, int vid, int pid,
                               SuitType equipSuit, SuitStats stats)
        {
            if (equipButton == null || villagerLabel == null || buttonImage == null)
            {
                Debug.LogError("[EquipEntry] Missing serialized references on prefab!");
                return false;
            }

            simState = state;
            inputBuffer = buffer;
            villagerID = vid;
            controlledPID = pid;
            suit = equipSuit;
            suitStats = stats;

            villagerLabel.text = "Villager " + vid + "  -  " + suit +
                                 "  (" + stats.foodCost + "f " + stats.materialCost + "m)";

            equipButton.onClick.AddListener(OnEquipClicked);
            initialized = true;
            return true;
        }

        public void Refresh()
        {
            if (!initialized || simState == null) return;

            bool canAfford =
                simState.players[controlledPID].food >= suitStats.foodCost &&
                simState.players[controlledPID].materials >= suitStats.materialCost;

            bool enabled = canAfford && HasSuitDrafted();

            equipButton.interactable = enabled;
            buttonImage.color = enabled ? affordColor : cantAffordColor;
        }

        // Replicates CommandProcessor.PlayerHasSuitDrafted, which is private.
        // It reads only public state, so this is a View-side read rather than
        // a duplicated rule -- but it will drift if that gate ever changes.
        private bool HasSuitDrafted()
        {
            int[] drafted = simState.players[controlledPID].draftedSuits;
            if (drafted == null) return false;

            for (int i = 0; i < drafted.Length; i++)
            {
                if (drafted[i] == (int)suit) return true;
            }
            return false;
        }

        private void OnEquipClicked()
        {
            if (simState == null || inputBuffer == null) return;

            GameCommand cmd = new GameCommand
            {
                type = CommandType.Equip,
                playerID = controlledPID,
                villagerID = villagerID,
                value = (int)suit,
                issuedOnTick = simState.tickCount
            };
            inputBuffer.EnqueueCommand(cmd);
        }

        private void OnDestroy()
        {
            if (equipButton != null)
                equipButton.onClick.RemoveAllListeners();
        }
    }
}