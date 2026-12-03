namespace NodeWar.Lobby
{
    /// <summary>Tab identity, separate from the legacy PanelType. Append only.</summary>
    public enum LobbyPageID
    {
        Home,
        Workshop,
        Shop,
        Social,
        Guild
    }

    internal static class LobbyPageMotion
    {
        internal static int PillIndex(LobbyPageID page)
        {
            switch (page)
            {
                case LobbyPageID.Shop: return 0;
                case LobbyPageID.Workshop: return 1;
                case LobbyPageID.Home: return 2;
                case LobbyPageID.Social: return 3;
                case LobbyPageID.Guild: return 4;
                default: throw new System.ArgumentOutOfRangeException(nameof(page));
            }
        }

        // Moving right through the pills moves the content left.
        internal static int ContentDirection(LobbyPageID from, LobbyPageID to) =>
            System.Math.Sign(PillIndex(from) - PillIndex(to));
    }
}
