namespace NodeWar.UI
{
    public interface IDraftInteraction
    {
        bool IsLocalPlayerTurn();
        void SetHighlightedPick(int slotIndex);
        void ConfirmLocalPlacement(int slotIndex, int gridX, int gridZ);
        UnityEngine.Vector3 GridToWorld(int gridX, int gridZ);
        bool WorldToGrid(UnityEngine.Vector3 worldPos, out int gridX, out int gridZ);
    }
}
