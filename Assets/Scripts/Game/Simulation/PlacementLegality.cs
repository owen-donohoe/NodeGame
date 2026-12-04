namespace NodeWar.Simulation
{
    /// <summary>Shared spatial legality; draft callers separately validate turns and picks.</summary>
    public static class PlacementLegality
    {
        /// <summary>
        /// May <paramref name="district"/> be built at (<paramref name="x"/>,
        /// <paramref name="z"/>)? <paramref name="occupied"/> is row-major like
        /// the board's own arrays, true where a district already stands; null
        /// means nothing is built yet. Board cells holding a fixed placement
        /// (the Cores) are always taken, whatever <paramref name="occupied"/> says.
        /// </summary>
        public static bool CanPlace(BoardConfigData board, bool[] occupied, DistrictType district, int x, int z)
        {
            if (!IsDraftable(district)) return false;
            if (x < 0 || x >= board.gridCols || z < 0 || z >= board.gridRows) return false;

            long cells = (long)board.gridCols * board.gridRows;
            if (board.terrain == null || board.districtSlots == null) return false;
            if (board.terrain.Length != cells || board.districtSlots.Length != cells) return false;

            int cell = z * board.gridCols + x;
            if (occupied != null && (occupied.Length != cells || occupied[cell])) return false;
            if (IsFixedCell(board, x, z)) return false;
            if (!board.districtSlots[cell]) return false;

            if (district == DistrictType.Pier)
            {
                if (board.terrain[cell] != TerrainType.Lake) return false;
                bool[] shoal = ShoalPath.Derive(board);
                return shoal != null && !shoal[cell];
            }
            return board.terrain[cell] == TerrainType.Land || board.terrain[cell] == TerrainType.Lake;
        }

        public static bool IsDraftable(DistrictType district)
        {
            return DistrictRoster.IsActive(district)
                && district != DistrictType.None && district != DistrictType.Core;
        }

        private static bool IsFixedCell(BoardConfigData board, int x, int z)
        {
            if (board.initialPlacements == null) return false;
            for (int i = 0; i < board.initialPlacements.Length; i++)
                if (board.initialPlacements[i].gridX == x && board.initialPlacements[i].gridZ == z) return true;
            return false;
        }
    }
}
