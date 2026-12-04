namespace NodeWar.Grid
{
    public static class TerrainLevel
    {
        public const int Ocean = -1;
        public const int Lake = 0;
        public const int MaxLand = 9;
        public static bool IsLand(int level) => level >= 1;
        public static bool IsWalkable(int level) => IsLand(level);
    }
}
