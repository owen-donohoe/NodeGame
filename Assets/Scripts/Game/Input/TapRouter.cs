using NodeWar.Settings;
using UnityEngine;
using System;

namespace NodeWar.Input
{
    public class TapRouter : MonoBehaviour
    {
        [SerializeField] private bool verboseLogging = false;

        private PointerGestureSource source;
        private SelectionSystem selection;
        private CommandSystem commands;
        private INodeInspector panel;
        private ICameraGestures cameraController;

        public void SetCameraController(ICameraGestures controller)
        {
            cameraController = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public void Initialize(PointerGestureSource gestureSource,
                               SelectionSystem selectionSystem,
                               CommandSystem commandSystem,
                               INodeInspector panelManager)
        {
            Unsubscribe();

            source = gestureSource ?? throw new ArgumentNullException(nameof(gestureSource));
            selection = selectionSystem ?? throw new ArgumentNullException(nameof(selectionSystem));
            commands = commandSystem ?? throw new ArgumentNullException(nameof(commandSystem));
            panel = panelManager ?? throw new ArgumentNullException(nameof(panelManager));

            Subscribe();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private bool subscribed;

        private void Subscribe()
        {
            if (source == null || subscribed) return;
            source.OnTap += HandleTap;
            source.OnHold += HandleHold;
            source.OnTwoFingerTap += HandleTwoFingerTap;
            source.OnDoubleTapGround += HandleDoubleTapGround;
            source.OnDoubleTapVillager += HandleDoubleTapVillager;
            source.OnDoubleTapNode += HandleDoubleTapNode;
            source.OnTripleTapNode += HandleTripleTapNode;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (source == null || !subscribed) return;
            source.OnTap -= HandleTap;
            source.OnHold -= HandleHold;
            source.OnTwoFingerTap -= HandleTwoFingerTap;
            source.OnDoubleTapGround -= HandleDoubleTapGround;
            source.OnDoubleTapVillager -= HandleDoubleTapVillager;
            source.OnDoubleTapNode -= HandleDoubleTapNode;
            source.OnTripleTapNode -= HandleTripleTapNode;
            subscribed = false;
        }
        private void HandleTap(GestureTarget target)
        {
            switch (target.kind)
            {
                case GestureTargetKind.Villager:
                {
                    NodeWar.Settings.InputAction action = source.ActionFor(NodeWar.Settings.InputSlot.TapVillager);
                    if (selection.TapVillager(target.id, action))
                    {
                        panel.ClosePanel();
                        Log("villager " + target.id + " selected");
                        return;
                    }

                    Log("villager " + target.id + " not selectable -> treated as empty");
                    ClearEverything();
                    return;
                }
                case GestureTargetKind.Node:
                {
                    if (!selection.IsValidNode(target.id)) return;
                    if (selection.AreAllResidentsSelected(target.id)) return;
                    bool hasSelection = selection.SelectedVillagerIDs.Count > 0;

                    if (hasSelection)
                    {
                        commands.IssueMoveTo(target.id);
                        Log("move order to node " + target.id);
                        return;
                    }
                    panel.OpenForNode(target.id);
                    Log("panel for node " + target.id);
                    return;
                }
                default:
                    Log("empty tap -> clear");
                    ClearEverything();
                    return;
            }
        }
        private void HandleHold(GestureTarget target)
        {
            if (target.kind == GestureTargetKind.None) return;
            int node = target.kind == GestureTargetKind.Villager
                ? selection.NodeOfVillager(target.id) : target.id;
            if (node < 0) return;
            panel.OpenForNode(node);
            Log("hold info node " + node);
        }

        private void HandleTwoFingerTap()
        {
            switch (source.ActionFor(NodeWar.Settings.InputSlot.TwoFingerTap))
            {
                case NodeWar.Settings.InputAction.ClearSelection:
                    selection.ClearSelection();
                    break;
                case NodeWar.Settings.InputAction.ReturnToCore:
                    cameraController.RecentreOnHome();
                    break;
            }
            Log("two-finger tap");
        }

        private void HandleDoubleTapGround()
        {
            switch (source.ActionFor(NodeWar.Settings.InputSlot.DoubleTapGround))
            {
                case NodeWar.Settings.InputAction.ReturnToCore:
                    cameraController.RecentreOnHome();
                    break;
                case NodeWar.Settings.InputAction.SelectAllIdle: SelectAllIdle(); break;
                case NodeWar.Settings.InputAction.ToggleFitDefaultZoom:
                    cameraController.ToggleFitDefaultZoom();
                    break;
            }
            Log("double-tap ground");
        }

        private void HandleDoubleTapVillager(GestureTarget target)
        {
            switch (source.ActionFor(NodeWar.Settings.InputSlot.DoubleTapVillager))
            {
                case NodeWar.Settings.InputAction.SelectAllIdle: SelectAllIdle(); break;
                case NodeWar.Settings.InputAction.SelectAllOnNode:
                    selection.SelectAllOnNodeOf(target.id);
                    panel.ClosePanel();
                    break;
            }
            Log("double-tap villager " + target.id);
        }

        private void SelectAllIdle()
        {
            selection.SelectAllIdle();
            panel.ClosePanel();
        }

        private void HandleDoubleTapNode(GestureTarget target)
        {
            if (!selection.IsValidNode(target.id)) return;
            selection.SelectIdleOnNode(target.id);
            panel.ClosePanel();
        }

        private void HandleTripleTapNode(GestureTarget target)
        {
            if (!selection.IsValidNode(target.id)) return;
            selection.SelectAllOnNode(target.id);
            panel.ClosePanel();
        }

        private void ClearEverything()
        {
            selection.ClearSelection();
            panel.ClosePanel();
        }

        private void Log(string message)
        {
            if (verboseLogging) Debug.Log("[TAP] " + message);
        }
    }
}
