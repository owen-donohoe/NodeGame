using NodeWar.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using NodeWar.Simulation;
using System.Collections.Generic;
using UnityEngine.EventSystems;

namespace NodeWar.Input
{
    public class SelectionSystem : MonoBehaviour
    {
        [Tooltip("Per-click selection logging. Off by default -- it fires on every " +
                 "mouse release and drowns out networking/draft logs.")]
        [SerializeField] private bool verboseSelectionLogging = false;

        private SimulationState simState;
        private int localPlayerID = 0;

        private List<int> selectedVillagerIDs = new List<int>();
        public IReadOnlyList<int> SelectedVillagerIDs => selectedVillagerIDs;

        private bool isDragging = false;
        private Vector2 dragStartScreenPos;
        private const float DRAG_THRESHOLD = 10f;

        private Camera mainCam;

        private LayerMask villagerLayer;
        private Transform[] villagerTransforms;
        private IWorldPicking worldPicking;

        public void Initialize(SimulationState state, int playerID)
        {
            simState = state ?? throw new System.ArgumentNullException(nameof(state));
            localPlayerID = playerID;
            mainCam = Camera.main != null ? Camera.main : throw new System.InvalidOperationException("Selection requires a camera.");
            villagerLayer = LayerMask.GetMask("Villagers");
        }

        public void SetPlayerID(int id)
        {
            localPlayerID = id;
            ClearSelection();
        }

        public void SetVillagerTransforms(Transform[] transforms)
        {
            villagerTransforms = transforms;
        }

        public void SetWorldPicking(IWorldPicking picking)
        {
            worldPicking = picking ?? throw new System.ArgumentNullException(nameof(picking));
        }
        public void SetGestureRouted(bool routed)
        {
            gestureRouted = routed;
        }

        private bool gestureRouted = false;
        public bool IsSelectable(int villagerID)
        {
            if (simState == null) return false;
            if (villagerID < 0 || villagerID >= simState.villagers.Length) return false;

            VillagerData v = simState.villagers[villagerID];
            if (v.ownerID != localPlayerID) return false;
            if (v.state == VillagerState.Dead) return false;
            if (v.isConsumed) return false;

            return true;
        }
        public bool SelectSingle(int villagerID)
        {
            if (!IsSelectable(villagerID)) return false;

            selectedVillagerIDs.Clear();
            selectedVillagerIDs.Add(villagerID);
            return true;
        }

        public bool TapVillager(int villagerID, NodeWar.Settings.InputAction action)
        {
            if (!IsSelectable(villagerID)) return false;
            SelectionRules.TapVillager(selectedVillagerIDs, villagerID, action);
            return true;
        }
        public int NodeOfVillager(int villagerID)
        {
            if (simState == null || villagerID < 0 || villagerID >= simState.villagers.Length) return -1;
            return simState.villagers[villagerID].currentNodeID;
        }
        public void SelectAllIdle()
        {
            if (simState == null) return;
            selectedVillagerIDs.Clear();
            for (int i = 0; i < simState.villagers.Length; i++)
                if (IsSelectable(i) && simState.villagers[i].state == VillagerState.Idle)
                    selectedVillagerIDs.Add(i);
        }
        public void SelectAllOnNodeOf(int villagerID)
        {
            if (simState == null || villagerID < 0 || villagerID >= simState.villagers.Length) return;
            int node = simState.villagers[villagerID].currentNodeID;
            SelectAllOnNode(node);
        }

        public bool IsValidNode(int node) => SelectionRules.IsValidNode(simState, node);

        public void SelectIdleOnNode(int node)
        {
            if (IsValidNode(node)) SelectionRules.CollectOnNode(simState, localPlayerID, node, true, selectedVillagerIDs);
        }

        public void SelectAllOnNode(int node)
        {
            if (IsValidNode(node)) SelectionRules.CollectOnNode(simState, localPlayerID, node, false, selectedVillagerIDs);
        }

        public bool AreAllResidentsSelected(int node) =>
            SelectionRules.AllResidentsSelected(simState, localPlayerID, node, selectedVillagerIDs);

        private void Update()
        {
            if (simState == null) return;
            if (gestureRouted) return;

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                    return;

                isDragging = true;
                dragStartScreenPos = mouse.position.ReadValue();
            }

            if (mouse.leftButton.wasReleasedThisFrame && isDragging)
            {
                isDragging = false;
                Vector2 releasePos = mouse.position.ReadValue();
                float dragDistance = Vector2.Distance(dragStartScreenPos, releasePos);

                if (verboseSelectionLogging)
                    Debug.Log("[SEL] Left released. Drag distance: " + dragDistance);

                // Legacy mouse path only. A drag no longer selects anything --
                // the lasso is a long-press gesture now, and arrives through
                // the gesture source rather than from a mouse read here.
                if (dragDistance < DRAG_THRESHOLD)
                {
                    TryClickSelect(releasePos);
                }

                if (verboseSelectionLogging)
                {
                    Debug.Log("[SEL] After select action. Selected count: " + selectedVillagerIDs.Count);
                    for (int i = 0; i < selectedVillagerIDs.Count; i++)
                        Debug.Log("[SEL]   Selected villager ID: " + selectedVillagerIDs[i]);
                }
            }
        }

        private void TryClickSelect(Vector2 screenPos)
        {
            bool shiftHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

            Ray ray = mainCam.ScreenPointToRay(screenPos);

            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 100f, villagerLayer))
            {
                int id = worldPicking.VillagerId(hit.collider);
                if (IsSelectable(id))
                {
                    if (shiftHeld) TapVillager(id, NodeWar.Settings.InputAction.AddRemove);
                    else SelectSingle(id);
                    return;
                }
            }
            // Clicked nothing valid
            if (!shiftHeld)
                ClearSelection();
        }
        public void ApplyLasso(IReadOnlyList<Vector2> points)
        {
            if (simState == null || mainCam == null) return;
            float radius = gestureSource != null ? gestureSource.CurrentPaintRadiusPx
                : ScreenMetrics.MmToPixels(fallbackThresholds.paintRadiusMm);
            if (!LassoGeometry.IsValid(points, radius)) return;
            PaintBounds bounds = LassoGeometry.Bounds(points, radius);
            lassoSelection.Clear();

            for (int i = 0; i < simState.villagers.Length; i++)
            {
                VillagerData v = simState.villagers[i];
                if (v.ownerID != localPlayerID) continue;
                if (v.state == VillagerState.Dead) continue;
                if (v.isConsumed) continue;

                Vector3 worldPos;
                if (villagerTransforms != null && i < villagerTransforms.Length && villagerTransforms[i] != null)
                {
                    worldPos = villagerTransforms[i].position;
                }
                else if (!worldPicking.TryGetNodePosition(v.currentNodeID, out worldPos))
                {
                    continue;
                }

                Vector3 screenPos = mainCam.WorldToScreenPoint(worldPos);

                // Behind the camera projects with negative z and would otherwise
                // land at a mirrored screen point, selecting villagers the
                // player cannot see.
                if (screenPos.z <= 0) continue;

                Vector2 flat = new Vector2(screenPos.x, screenPos.y);
                if (!bounds.Contains(new GesturePoint(flat.x, flat.y))) continue;
                if (!LassoGeometry.Contains(points, flat, radius)) continue;

                lassoSelection.Add(i);
            }

            SelectionRules.ReplaceLassoIfAny(selectedVillagerIDs, lassoSelection);

            if (verboseSelectionLogging)
                Debug.Log("[SEL] Lasso selected " + selectedVillagerIDs.Count + " villagers");
        }

        public void ClearSelection()
        {
            selectedVillagerIDs.Clear();
        }
        public void DropVillagersFrom(int count)
        {
            selectedVillagerIDs.RemoveAll(id => id >= count);
        }

        public bool IsSelected(int villagerID)
        {
            for (int i = 0; i < selectedVillagerIDs.Count; i++)
            {
                if (selectedVillagerIDs[i] == villagerID) return true;
            }
            return false;
        }
        public void SetGestureSource(PointerGestureSource source)
        {
            if (gestureSource != null)
                gestureSource.OnLassoComplete -= ApplyLasso;

            gestureSource = source;

            if (gestureSource != null)
                gestureSource.OnLassoComplete += ApplyLasso;
        }

        private PointerGestureSource gestureSource;

        private readonly GestureThresholds fallbackThresholds = new GestureThresholds();
        private readonly List<int> lassoSelection = new List<int>();

        private void OnDestroy()
        {
            if (gestureSource != null)
                gestureSource.OnLassoComplete -= ApplyLasso;
        }
    }
}
