using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    /// <summary>Owns a lobby tab subtree and its visibility lifecycle.</summary>
    public abstract class LobbyPage
    {
        public LobbyPageID ID { get; private set; }

        /// <summary>The page's own subtree. Added to the page host on registration.</summary>
        public VisualElement Root { get; private set; }

        protected LobbyPage(LobbyPageID id, VisualElement root)
        {
            ID = id;
            Root = root;
            Root.AddToClassList("lb-page");
        }

        /// <summary>Called when this page becomes the visible one. Refresh data here.</summary>
        public virtual void OnShow() { }

        /// <summary>Called when this page is being hidden. Cancel pending work here.</summary>
        public virtual void OnHide() { }
    }
}
