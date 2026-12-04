namespace NodeWar.Backend
{
    /// <summary>Prevents in-flight responses from being cached after an account switch.</summary>
    public static class RememberGuard
    {
        public static bool HasInventoryState(PlayerState state) => state?.Rank != null &&
            state.Inventory?.OwnedVariants != null && state.Inventory.OwnedSkins != null;

        public static bool ShouldRemember(string requestedFor, string currentPlayerId)
        {
            if (string.IsNullOrEmpty(requestedFor)) return false;
            if (string.IsNullOrEmpty(currentPlayerId)) return false;
            return requestedFor == currentPlayerId;
        }
    }
}
