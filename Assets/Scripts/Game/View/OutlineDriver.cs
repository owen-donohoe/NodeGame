using NodeWar.Input;
using NodeWar.Simulation;
using NodeWar.View.Outline;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NodeWar.View
{
    public sealed class OutlineDriver : MonoBehaviour
    {
        private SimulationState state;
        private SelectionSystem selection;
        private INodeInspectionSource panel;
        private Camera cam;

        private OutlineGroup[] villagerGroups;
        private OutlineGroup[] nodeGroups;

        private int hoveredVillager = -1;
        private int inspectedNode = -1;

        private LayerMask villagerLayer;

        // How far a node's outline leans from grey toward its owner's colour.
        // Fields rather than constants so they can be tuned live in Play mode;
        // this component is added at runtime, so there is no Inspector value to
        // persist and the defaults here are the shipped ones.
        [Tooltip("Tint of a fully held node's outline, 0 = grey, 1 = the owner's colour. " +
                 "A node part-way claimed, either way, is proportionally closer to grey.")]
        [SerializeField, Range(0f, 1f)] private float ownedTintStrength = 0.8f;

        [Tooltip("Tint of a Core's outline. A Core has no claim bar, so it is always fully held.")]
        [SerializeField, Range(0f, 1f)] private float coreTintStrength = 0.8f;

        [Tooltip("How far a villager's Present line leans from the palette's " +
                 "near-white toward its owner's colour. Full, so the line is the " +
                 "player's colour rather than a wash of it. PlayerColors are " +
                 "already pale -- P0 is (0.40, 0.60, 1.00) -- so a lerp toward " +
                 "white costs hue before it costs brightness, and whose villager " +
                 "it is stops reading at a glance. The earlier 0.85 was chosen " +
                 "when the line was 1.6px, where a saturated hairline read as " +
                 "dirt on the board; at 6px it reads as the player.")]
        [SerializeField, Range(0f, 1f)] private float presenceTintStrength = 1f;

        private int claimThreshold = 10000;

        public void Initialize(SimulationState simulationState, SelectionSystem selectionSystem,
                               Camera camera, int claimThresholdValue)
        {
            state = simulationState ?? throw new System.ArgumentNullException(nameof(simulationState));
            selection = selectionSystem ?? throw new System.ArgumentNullException(nameof(selectionSystem));
            cam = camera != null ? camera : throw new System.ArgumentNullException(nameof(camera));
            claimThreshold = claimThresholdValue > 0 ? claimThresholdValue : 10000;

            // The same mask SelectionSystem raycasts against, so hover and the
            // tap that follows it can never disagree about what is under the
            // pointer.
            villagerLayer = LayerMask.GetMask("Villagers");
        }

        public void SetVillagerGroups(OutlineGroup[] groups) => villagerGroups = groups;

        public void SetNodeGroups(OutlineGroup[] groups) => nodeGroups = groups;
        public void BindPanel(INodeInspectionSource panelManager)
        {
            if (panel != null)
            {
                panel.NodeInspected -= OnNodeInspected;
            }

            panel = panelManager ?? throw new System.ArgumentNullException(nameof(panelManager));

            panel.NodeInspected += OnNodeInspected;
        }
        public void OnPlayerSideChanged(int playerID)
        {
            SetHovered(-1);
        }

        private void OnNodeInspected(int nodeID) => inspectedNode = nodeID;

        private void OnDestroy()
        {
            if (panel == null) return;

            panel.NodeInspected -= OnNodeInspected;
        }

        // After the movement and slot code has placed things for the frame, so
        // the raycast hits villagers where they are being drawn rather than
        // where they were last frame.
        private void LateUpdate()
        {
            if (state == null || selection == null) return;

            // Hover first. SyncVillagers reads the group's *resolved* style to
            // decide whether the owner tint applies, so the hover intent for
            // this frame has to already be on the group by the time it runs.
            UpdateHover();
            SyncVillagers();
            SyncNodeSelection();
        }
        private void UpdateHover()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cam == null)
            {
                SetHovered(-1);
                return;
            }

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

            if (!Physics.Raycast(ray, out RaycastHit hit, 100f, villagerLayer))
            {
                SetHovered(-1);
                return;
            }

            VillagerView view = hit.collider.GetComponentInParent<VillagerView>();
            if (view == null)
            {
                SetHovered(-1);
                return;
            }

            int id = view.GetVillagerID();

            // Both the ownership rule and the switch-awareness come from here.
            // IsSelectable reads SelectionSystem's current localPlayerID and
            // already means "ours, alive, not consumed", so Tab moves hover to
            // the other side's villagers with no further bookkeeping, and an
            // opponent's villager never lights up.
            SetHovered(selection.IsSelectable(id) ? id : -1);
        }

        private void SetHovered(int villagerID)
        {
            if (hoveredVillager == villagerID) return;

            ApplyIntent(villagerGroups, hoveredVillager, OutlineStyle.Hover, false);
            hoveredVillager = villagerID;
            ApplyIntent(villagerGroups, hoveredVillager, OutlineStyle.Hover, true);
        }
        private void SyncVillagers()
        {
            if (villagerGroups == null) return;

            int count = Mathf.Min(villagerGroups.Length, state.villagers.Length);

            for (int i = 0; i < count; i++)
            {
                OutlineGroup group = villagerGroups[i];
                if (group == null) continue;

                bool alive = IsAlive(i);

                group.SetIntent(OutlineStyle.Present, alive);
                group.SetIntent(OutlineStyle.Selected, alive && selection.IsSelected(i));

                group.SetTint(PresenceTint(group, i));
            }
        }
        private Color PresenceTint(OutlineGroup group, int villagerID)
        {
            if (group.Style != OutlineStyle.Present) return Color.clear;

            Color tint = PlayerColors.For(state.villagers[villagerID].ownerID);
            tint.a = presenceTintStrength;
            return tint;
        }

        private void SyncNodeSelection()
        {
            if (nodeGroups == null) return;

            for (int i = 0; i < nodeGroups.Length; i++)
            {
                OutlineGroup group = nodeGroups[i];
                if (group == null) continue;

                bool inspected = i == inspectedNode;

                // Re-read every frame while inspected: the claim bar moves under
                // an open node, and the outline is how the player watches it go.
                // Cleared as soon as it is not, so nothing else that outlines a
                // node later inherits a stale ownership colour.
                group.SetTint(inspected && i < state.nodes.Length ? OwnershipTint(state.nodes[i]) : Color.clear);
                group.SetIntent(OutlineStyle.Selected, inspected);
            }
        }
        private Color OwnershipTint(NodeData node)
        {
            int leaner;
            float strength;

            if (node.districtType == DistrictType.Core && node.ownerID >= 0)
            {
                leaner = node.ownerID;
                strength = coreTintStrength;
            }
            else if (node.claimBar != 0)
            {
                leaner = node.claimBar > 0 ? 0 : 1;
                float lean = Mathf.Abs((float)node.claimBar) / claimThreshold;
                strength = Mathf.Clamp01(lean) * ownedTintStrength;
            }
            else
            {
                leaner = -1;
                strength = 0f;
            }

            Color tint = Color.Lerp(PlayerColors.Neutral, PlayerColors.For(leaner), strength);
            tint.a = 1f;
            return tint;
        }
        private bool IsAlive(int villagerID)
        {
            if (villagerID < 0 || villagerID >= state.villagers.Length) return false;

            VillagerData v = state.villagers[villagerID];
            return v.state != VillagerState.Dead && !v.isConsumed;
        }

        private static void ApplyIntent(OutlineGroup[] groups, int index,
                                        OutlineStyle style, bool active)
        {
            if (groups == null) return;
            if (index < 0 || index >= groups.Length) return;
            if (groups[index] == null) return;

            groups[index].SetIntent(style, active);
        }
    }
}
