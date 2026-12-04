namespace NodeWar.Grid
{
    public sealed class GridMap
    {
        public int Version;
        public string Id;
        public int Width, Height;
        public int[] Terrain;
        public int MaxLinkTiles;
        public int DraftPlacementsPerSeat;
        public Home[] Homes;
        public NeutralDistrict[] Neutrals;
    }

    public struct Home
    {
        public int Seat, Team, TypeId, X, Z;
    }

    public struct NeutralDistrict
    {
        public int TypeId, X, Z;
    }
}
