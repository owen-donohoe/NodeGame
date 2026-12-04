using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    public class LobbyToast
    {
        private const long DefaultVisibleMs = 1700;

        private readonly Label label;
        private readonly long visibleMs;
        private IVisualElementScheduledItem hideItem;

        public LobbyToast(Label label, long visibleMs = DefaultVisibleMs)
        {
            this.label = label ?? throw new System.ArgumentNullException(nameof(label));
            this.visibleMs = visibleMs;
        }

        public void Show(string message)
        {
            label.text = message;
            label.AddToClassList("ui-toast--on");

            if (hideItem != null) hideItem.Pause();
            hideItem = label.schedule.Execute(() => label.RemoveFromClassList("ui-toast--on"));
            hideItem.ExecuteLater(visibleMs);
        }
    }
}
