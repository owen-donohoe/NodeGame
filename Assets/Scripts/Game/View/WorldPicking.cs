using System;
using NodeWar.Input;
using UnityEngine;

namespace NodeWar.View
{
    public sealed class WorldPicking : IWorldPicking
    {
        private readonly VillagerPositioner[] nodes;

        public WorldPicking(VillagerPositioner[] nodes)
        {
            this.nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
        }

        public int VillagerId(Collider collider)
        {
            var view = collider.GetComponentInParent<VillagerView>();
            return view != null ? view.GetVillagerID() : -1;
        }

        public int NodeId(Collider collider)
        {
            var view = collider.GetComponentInParent<NodeView>();
            return view != null ? view.GetNodeID() : -1;
        }

        public bool TryGetNodePosition(int nodeID, out Vector3 position)
        {
            if (nodeID >= 0 && nodeID < nodes.Length && nodes[nodeID] != null)
            {
                position = nodes[nodeID].transform.position;
                return true;
            }
            position = default;
            return false;
        }
    }
}
