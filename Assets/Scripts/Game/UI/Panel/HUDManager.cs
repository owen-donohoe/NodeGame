using UnityEngine;
using TMPro;
using NodeWar.Simulation;
using NodeWar.Contracts;

namespace NodeWar.UI
{
    public class HUDManager : MonoBehaviour
    {
        [Header("Resource Wheels (assign WheelDisplay on each box)")]
        [SerializeField] private WheelDisplay foodWheel;
        [SerializeField] private WheelDisplay materialsWheel;
        [SerializeField] private WheelDisplay metalWheel;

        [Header("Villager Count")]
        [SerializeField] private TextMeshProUGUI villagerCountText;

        [Header("Breach Displays")]
        [SerializeField] private BreachDisplay p0BreachDisplay;
        [SerializeField] private BreachDisplay p1BreachDisplay;

        [Header("Player Colors")]
        [SerializeField] private Color p0Color = new Color(0.40f, 0.60f, 1.00f);
        [SerializeField] private Color p1Color = new Color(1.00f, 0.40f, 0.40f);
        private SimulationState simState;
        private IControlledPlayerSource controlledPlayerSource;
        private bool initialized = false;
        private int lastControlledPID = -1;
        private int lastFood = -1;
        private int lastMaterials = -1;
        private int lastMetal = -1;

        public void Initialize(SimulationState state, IControlledPlayerSource playerSource, int breachThreshold)
        {
            if (foodWheel == null || materialsWheel == null || metalWheel == null ||
                p0BreachDisplay == null || p1BreachDisplay == null || villagerCountText == null)
                throw new System.InvalidOperationException("HUD display references are required.");
            simState = state ?? throw new System.ArgumentNullException(nameof(state));
            controlledPlayerSource = playerSource ?? throw new System.ArgumentNullException(nameof(playerSource));

            int pid = playerSource.GetCurrentPlayerID();
            lastControlledPID = pid;

            PlayerData p = state.players[pid];
            foodWheel.Initialize(p.food);
            materialsWheel.Initialize(p.materials);
            metalWheel.Initialize(p.metal);
            lastFood = p.food;
            lastMaterials = p.materials;
            lastMetal = p.metal;

            p0BreachDisplay.Initialize(0, p0Color, breachThreshold);
            p1BreachDisplay.Initialize(1, p1Color, breachThreshold);

            initialized = true;
        }

        private void Update()
        {
            if (!initialized) return;

            RefreshResources();
            RefreshBreaches();
            RefreshVillagerCount();
        }

        private void RefreshResources()
        {
            int pid = controlledPlayerSource.GetCurrentPlayerID();

            // Tab was pressed -- snap all wheels to new player's values (no animation)
            if (pid != lastControlledPID)
            {
                lastControlledPID = pid;
                PlayerData p = simState.players[pid];
                foodWheel.Initialize(p.food);
                materialsWheel.Initialize(p.materials);
                metalWheel.Initialize(p.metal);
                lastFood = p.food;
                lastMaterials = p.materials;
                lastMetal = p.metal;
                return;
            }

            PlayerData player = simState.players[pid];

            if (player.food != lastFood)
            {
                foodWheel.SetValue(player.food);
                lastFood = player.food;
            }
            if (player.materials != lastMaterials)
            {
                materialsWheel.SetValue(player.materials);
                lastMaterials = player.materials;
            }
            if (player.metal != lastMetal)
            {
                metalWheel.SetValue(player.metal);
                lastMetal = player.metal;
            }
        }

        private void RefreshBreaches()
        {
            p0BreachDisplay.UpdateBreachCount(simState.players[0].breachCount);
            p1BreachDisplay.UpdateBreachCount(simState.players[1].breachCount);
        }

        private void RefreshVillagerCount()
        {
            int p0c = 0, p1c = 0;
            for (int i = 0; i < simState.villagers.Length; i++)
            {
                if (simState.villagers[i].isConsumed) continue;
                if (simState.villagers[i].ownerID == 0) p0c++;
                else p1c++;
            }
            villagerCountText.text = "P0: " + p0c + "/25    P1: " + p1c + "/25";
        }
    }
}