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
        }

        public void HighlightNode(int nodeID, Color tint)
        {
            nodes[nodeID].TriggerHighlight(tint);
        }
    }
}
