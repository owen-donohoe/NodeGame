using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    /// <summary>Labels a page whose layout is unavailable.</summary>
    public class PlaceholderPage : LobbyPage
    {
        public PlaceholderPage(LobbyPageID id, string dueIn)
            : base(id, Build(id, dueIn))
        {
        }

        private static VisualElement Build(LobbyPageID id, string dueIn)
        {
            VisualElement root = new VisualElement();
            root.name = "page-" + id.ToString().ToLowerInvariant();

            VisualElement box = new VisualElement();
            box.AddToClassList("lb-placeholder");
            box.style.flexGrow = 1;

            Label title = new Label(id.ToString());
            title.AddToClassList("lb-placeholder__label");
            title.style.fontSize = 22;

            Label note = new Label("Not built yet - " + dueIn);
            note.AddToClassList("lb-placeholder__label");

            box.Add(title);
            box.Add(note);
            root.Add(box);

            return root;
        }
    }
}
