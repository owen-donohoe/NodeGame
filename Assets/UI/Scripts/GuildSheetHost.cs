using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    internal sealed class GuildSheetHost
    {
        private readonly LobbySheet sheet;
        private VisualElement content;

        public GuildSheetHost(LobbySheet sheet)
        {
            this.sheet = sheet ?? throw new System.ArgumentNullException(nameof(sheet));
        }
        public bool IsShowing => sheet.IsShowing(content);
        public void Open(VisualElement value, bool large = false)
        {
            content = value;
            sheet.Open(value, large);
        }
        public void Close()
        {
            if (IsShowing) sheet.Close();
            content = null;
        }
    }
}
