namespace NodeWar.Grid
{
    public interface IGridTerrain
    {
        int Width { get; }
        int Height { get; }
        int HeightAt(int tile);
    }
}
