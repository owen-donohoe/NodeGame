using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using NodeWar.Simulation;

namespace NodeWar.Input
{
    public class CommandSystem : MonoBehaviour
    {
        private SimulationState simState;
        private InputBuffer inputBuffer;
        private SelectionSystem selectionSystem;
        private int localPlayerID = 0;

        private PointerGestureSource gestureSource;
        private bool gestureRouted;

        private static readonly Color p0HighlightColor = new Color(0.4f, 0.7f, 1f, 0.9f);
        private static readonly Color p1HighlightColor = new Color(1f, 0.4f, 0.5f, 0.9f);

        public void Initialize(SimulationState state, InputBuffer buffer, SelectionSystem selection, int playerID)
        {
            simState = state ?? throw new ArgumentNullException(nameof(state));
            inputBuffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            selectionSystem = selection ?? throw new ArgumentNullException(nameof(selection));
            localPlayerID = playerID;
        }
        public void SetGestureRouted(bool routed)
        {
            gestureRouted = routed;
        }

        public void SetGestureSource(PointerGestureSource source)
        {
            if (gestureSource != null)
            {
                gestureSource.OnSecondaryClick -= HandleSecondaryClick;
                gestureSource.OnOrderDragBegin -= HandleOrderDragBegin;
                gestureSource.OnOrderDragUpdate -= HandleOrderDragUpdate;
                gestureSource.OnOrderDragEnd -= HandleOrderDragEnd;
                gestureSource.OnOrderDrop -= HandleOrderDrop;
            }

            gestureSource = source;

            if (gestureSource != null)
            {
                gestureSource.OnSecondaryClick += HandleSecondaryClick;
                gestureSource.OnOrderDragBegin += HandleOrderDragBegin;
                gestureSource.OnOrderDragUpdate += HandleOrderDragUpdate;
                gestureSource.OnOrderDragEnd += HandleOrderDragEnd;
                gestureSource.OnOrderDrop += HandleOrderDrop;
            }
        }
        public event Action<IReadOnlyList<int>> OrderDragBegan;
        public event Action<int> OrderDragHover;
        public event Action OrderDragEnded;

        private int hoverNode = -1;

        private void HandleOrderDragBegin(Vector2 pos)
        {
            hoverNode = -1;
            if (!gestureRouted) return;
            OrderDragBegan?.Invoke(new List<int>(selectionSystem.SelectedVillagerIDs));
        }

        private void HandleOrderDragUpdate(Vector2 pos)
        {
            if (!gestureRouted) return;
            int node = gestureSource.NodeAt(pos);
            if (node == hoverNode) return;
            hoverNode = node;
            OrderDragHover?.Invoke(node);
        }

        // Issuing happens before the drag ends, so the pending route created by
        // MoveIssued is on the same frame as the hover route being dropped.
        private void HandleOrderDrop(int node)
        {
            if (gestureRouted && isActiveAndEnabled) IssueMoveTo(node);
        }

        private void HandleOrderDragEnd()
        {
            hoverNode = -1;
            OrderDragEnded?.Invoke();
        }

        private void HandleSecondaryClick(GestureTarget target)
        {
            if (!gestureRouted || !isActiveAndEnabled) return;
            if (target.kind == GestureTargetKind.Node) IssueMoveTo(target.id);
        }

        private void OnDestroy()
        {
            SetGestureSource(null);
        }

        public void SetPlayerID(int id)
        {
            localPlayerID = id;
        }
        public void SetOrderFeedback(IOrderFeedback feedback)
        {
            orderFeedback = feedback ?? throw new ArgumentNullException(nameof(feedback));
        }

        private IOrderFeedback orderFeedback;
        public event Action<int, IReadOnlyList<int>> MoveIssued;
        public void IssueMoveTo(int targetNode)
        {
            if (selectionSystem.SelectedVillagerIDs.Count == 0) return;
            if (targetNode < 0 || targetNode >= simState.nodes.Length) return;

            for (int i = 0; i < selectionSystem.SelectedVillagerIDs.Count; i++)
            {
                int villagerID = selectionSystem.SelectedVillagerIDs[i];

                GameCommand cmd = new GameCommand
                {
                    type = CommandType.Move,
                    playerID = localPlayerID,
                    villagerID = villagerID,
                    targetNodeID = targetNode,
                    issuedOnTick = simState.tickCount
                };

                inputBuffer.EnqueueCommand(cmd);
            }

            Color highlightColor = localPlayerID == 0 ? p0HighlightColor : p1HighlightColor;
            orderFeedback.HighlightNode(targetNode, highlightColor);

            // Copied before ClearSelection empties the list the IDs live in.
            if (MoveIssued != null)
                MoveIssued(targetNode, new List<int>(selectionSystem.SelectedVillagerIDs));

            selectionSystem.ClearSelection();
        }

        private void Update()
        {
            if (simState == null) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                TryIssueEquipCommand();
            }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                TryIssueRespawnCommand();
            }
        }

        private void TryIssueEquipCommand()
        {
            if (selectionSystem.SelectedVillagerIDs.Count == 0) return;

            for (int i = 0; i < selectionSystem.SelectedVillagerIDs.Count; i++)
            {
                int villagerID = selectionSystem.SelectedVillagerIDs[i];

                GameCommand cmd = new GameCommand
                {
                    type = CommandType.Equip,
                    playerID = localPlayerID,
                    villagerID = villagerID,
                    value = (int)SuitType.Warrior,  // TODO: suit picker UI
                    issuedOnTick = simState.tickCount
                };

                inputBuffer.EnqueueCommand(cmd);
            }
        }

        private void TryIssueRespawnCommand()
        {
            for (int i = 0; i < simState.villagers.Length; i++)
            {
                VillagerData v = simState.villagers[i];
                if (v.ownerID != localPlayerID) continue;
                if (v.state != VillagerState.Dead) continue;
                if (v.isConsumed) continue;

                GameCommand cmd = new GameCommand
                {
                    type = CommandType.Respawn,
                    playerID = localPlayerID,
                    villagerID = i,
                    issuedOnTick = simState.tickCount
                };

                inputBuffer.EnqueueCommand(cmd);
                return; // Only respawn one per press
            }
        }
    }
}