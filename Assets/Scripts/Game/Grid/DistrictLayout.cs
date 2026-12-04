using System;

namespace NodeWar.Grid
{
    public sealed class DistrictLayout
    {
        public int TypeId { get; }
        public int Width { get; }
        public int Height { get; }
        public AllowedTerrain Terrain { get; }
        public bool BlocksMovement { get; }
        public Gate[] Gates { get; }

        public DistrictLayout(int typeId, int width, int height, AllowedTerrain terrain = AllowedTerrain.Land, bool blocksMovement = false, Gate[] gates = null)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            TypeId = typeId;
            Width = width;
            Height = height;
            Terrain = terrain;
            BlocksMovement = blocksMovement;
            Gates = gates == null ? Array.Empty<Gate>() : (Gate[])gates.Clone();
            for (int i = 0; i < Gates.Length; i++)
            {
                Gate g = Gates[i];
                if (g.Dx < 0 || g.Dx >= width || g.Dz < 0 || g.Dz >= height || (g.Dx != 0 && g.Dx != width - 1 && g.Dz != 0 && g.Dz != height - 1))
                {
                    throw new ArgumentException("Gate must be on the body border.", nameof(gates));
                }

                for (int j = 0; j < i; j++)
                {
                    if (Gates[j].Dx == g.Dx && Gates[j].Dz == g.Dz)
                    {
                        throw new ArgumentException("Duplicate gate.", nameof(gates));
                    }
                }
            }
        }

        public static DistrictLayout Standard(int typeId, int width, int height) => new DistrictLayout(typeId, width, height);
        public static DistrictLayout Bridge(int typeId) => new DistrictLayout(typeId, 1, 3, AllowedTerrain.Lake, true, new[] { new Gate(0, 0), new Gate(0, 2) });
        internal bool IsDoor(int dx, int dz)
        {
            if (Gates.Length == 0)
            {
                return dx == 0 || dz == 0 || dx == Width - 1 || dz == Height - 1;
            }

            for (int i = 0; i < Gates.Length; i++)
            {
                if (Gates[i].Dx == dx && Gates[i].Dz == dz)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
