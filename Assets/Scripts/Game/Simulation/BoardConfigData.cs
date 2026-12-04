namespace NodeWar.Simulation
{
    /// <summary>Immutable board data; terrain and slots are row-major and required for new matches.</summary>
    [System.Serializable]
    public struct BoardConfigData
    {
        public const int DefaultLinkWeight = 4;

        public int gridCols;
        public int gridRows;
        public MapSymmetry symmetry; // default FlipZ (0)

        public int defaultLinkWeight;

        public int startingVillagersPerPlayer;
        public int startingFood;
        public int startingMaterials;
        public int startingMetal;

        public int ownedMultiplier;
        public int partiallyOwnedMultiplier;
        public int unownedMultiplier;
        public int enemyPartiallyOwnedMultiplier;
        public int enemyOwnedMultiplier;

        public InitialDistrictPlacement[] initialPlacements;

        /// <summary>What each cell is: Land, Lake, Ocean or DeepLake. Row-major.</summary>
        public TerrainType[] terrain;

        /// <summary>
        /// Which cells may take a drafted district: a Land slot takes any
        /// ordinary district; a Lake slot takes an ordinary district or a Pier outside shoals. Row-major. Open
        /// water without a slot and impassable water reject placement, and a Core's cell is not one.
        /// </summary>
        public bool[] districtSlots;

        /// <summary>The districts each player drafts on this map before their loadout.</summary>
        public DistrictType[] baseDraftDistrictsP0;
        public DistrictType[] baseDraftDistrictsP1;

        [System.Serializable]
        public struct InitialDistrictPlacement
        {
            public int gridX;
            public int gridZ;
            public DistrictType districtType;
            public int ownerID; // -1 = unowned, 0 = P0, 1 = P1
            public int claimBar; // Use +/-10000 for fully owned.
        }
    }
}
