namespace NodeWar.Simulation
{
    /// <summary>How a map maps onto itself when the two players trade places.</summary>
    public enum MapSymmetry
    {
        /// <summary>(x, z) trades with (x, rows-1-z): the players face each other across the middle row.</summary>
        FlipZ = 0,
        /// <summary>(x, z) trades with (cols-1-x, rows-1-z).</summary>
        HalfTurn = 1
    }
    /// <summary>Canonical shipped maps; returns fresh data so callers cannot mutate the catalog.</summary>
    public static class PremadeMaps
    {
        public const string Hourglass01Id = "hourglass-01";

        // O ocean, D deep lake, C Core, I island, L land slot, S lake slot, W open lake.
        private static readonly string[] Hourglass01Rows =
        {
            "OOOOOOO",
            "OSSCSSO",
            "OSWWWSO",
            "OSDIDSO",
            "OSWWWSO",
            "OSSCSSO",
            "OOOOOOO"
        };

        /// <summary>The shipped maps as a catalog: the one authority a peer, a log or the server checks against.</summary>
        public static readonly IBoardCatalog Catalog = new ShippedCatalog();

        private sealed class ShippedCatalog : IBoardCatalog
        {
            public bool TryGet(string mapId, out BoardConfigData board)
            {
                return PremadeMaps.TryGet(mapId, out board);
            }
        }

        /// <summary>Map-specific seat-swap symmetry; hourglass-01 reflects across Z.</summary>
        public static MapSymmetry SymmetryOf(string mapId)
        {
            if (mapId == Hourglass01Id) return MapSymmetry.FlipZ;
            throw new System.ArgumentException("Unknown map \"" + mapId + "\".", nameof(mapId));
        }

        /// <summary>The cell a cell trades places with under a symmetry, on a cols x rows grid.</summary>
        public static void Mirror(MapSymmetry symmetry, int cols, int rows, int x, int z, out int mirroredX, out int mirroredZ)
        {
            mirroredX = symmetry == MapSymmetry.HalfTurn ? cols - 1 - x : x;
            mirroredZ = rows - 1 - z;
        }
        public static bool TryGet(string mapId, out BoardConfigData board)
        {
            if (mapId == Hourglass01Id)
            {
                board = Hourglass01();
                return true;
            }
            board = default;
            return false;
        }

        public static BoardConfigData Hourglass01()
        {
            int rows = Hourglass01Rows.Length;
            int cols = Hourglass01Rows[0].Length;
            var terrain = new TerrainType[cols * rows];
            var slots = new bool[cols * rows];
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < cols; x++)
                {
                    int cell = z * cols + x;
                    switch (Hourglass01Rows[z][x])
                    {
                        case 'O': terrain[cell] = TerrainType.Ocean; break;
                        case 'L': terrain[cell] = TerrainType.Land; slots[cell] = true; break;
                        case 'C': terrain[cell] = TerrainType.Land; break;
                        case 'W': terrain[cell] = TerrainType.Lake; break;
                        case 'D': terrain[cell] = TerrainType.DeepLake; break;
                        case 'I': terrain[cell] = TerrainType.Land; break;
                        case 'S': terrain[cell] = TerrainType.Lake; slots[cell] = true; break;
                    }
                }

            return new BoardConfigData
            {
                gridCols = cols,
                gridRows = rows,
                symmetry = SymmetryOf(Hourglass01Id),
                defaultLinkWeight = BoardConfigData.DefaultLinkWeight,
                startingVillagersPerPlayer = 3,
                startingFood = 0,
                startingMaterials = 0,
                startingMetal = 0,
                ownedMultiplier = 50,
                partiallyOwnedMultiplier = 75,
                unownedMultiplier = 100,
                enemyPartiallyOwnedMultiplier = 150,
                enemyOwnedMultiplier = 200,
                initialPlacements = new[]
                {
                    new BoardConfigData.InitialDistrictPlacement
                    { gridX = 3, gridZ = 5, districtType = DistrictType.Core, ownerID = 0, claimBar = 10000 },
                    new BoardConfigData.InitialDistrictPlacement
                    { gridX = 3, gridZ = 1, districtType = DistrictType.Core, ownerID = 1, claimBar = -10000 }
                },
                terrain = terrain,
                districtSlots = slots,
                baseDraftDistrictsP0 = new[] { DistrictType.Farm, DistrictType.Mine, DistrictType.Village },
                baseDraftDistrictsP1 = new[] { DistrictType.Farm, DistrictType.Mine, DistrictType.Village }
            };
        }
    }
}
