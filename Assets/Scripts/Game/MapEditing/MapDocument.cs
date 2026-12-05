using System;
using NodeWar.Grid;

namespace NodeWar.MapEditing
{
    public sealed class MapDocument : IGridTerrain
    {
        private readonly int[] levels;

        public MapDocument(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            levels = new int[checked(width * height)];
            Array.Fill(levels, TerrainLevel.Ocean);
        }

        public int Width { get; }
        public int Height { get; }
        public int Revision { get; private set; }

        public int HeightAt(int tile)
        {
            if ((uint)tile >= (uint)levels.Length) throw new ArgumentOutOfRangeException(nameof(tile));
            return levels[tile];
        }

        internal void SetHeight(int tile, int level) => levels[tile] = level;
        internal void AdvanceRevision() => Revision++;
    }
}
