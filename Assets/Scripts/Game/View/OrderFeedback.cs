using System;
using NodeWar.Input;
using UnityEngine;

namespace NodeWar.View
{
    public sealed class OrderFeedback : IOrderFeedback
    {
        private readonly NodeView[] nodes;

        public OrderFeedback(NodeView[] nodes)
        {
            this.nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i] == null) throw new ArgumentException("Every node requires a view for order feedback.", nameof(nodes));
        }

        public void HighlightNode(int nodeID, Color tint)
        {
            nodes[nodeID].TriggerHighlight(tint);
        }
    }
}
