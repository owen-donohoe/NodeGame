using NodeWar.Contracts;
namespace NodeWar.Lobby
{
    /// <summary>Persisted loadout; JSON field names, including nodeIDs, are frozen.</summary>
    [System.Serializable]
    public struct LoadoutRecord
    {
        public string[] suitIDs;
        public string[] nodeIDs;
        public int[] suitEras;
        public int[] districtEras;
        public string[] skinIDs;

        public static LoadoutRecord From(LoadoutData loadout)
        {
            loadout = LoadoutData.Normalized(loadout);
            return new LoadoutRecord
            {
                suitIDs = loadout.suitIDs,
                nodeIDs = loadout.districtIDs,
                suitEras = loadout.suitEras,
                districtEras = loadout.districtEras,
                skinIDs = loadout.skinIDs
            };
        }

        private static int[] MigrateDistrictEras(int[] source)
        {
            var result = new int[LoadoutData.DistrictEraSlots];
            if (source == null) return result;
            for (int i = 0; i < source.Length; i++)
            {
                int target = NodeWar.Backend.DistrictMigration.CanonicalType(i);
                if (target == 0) continue;
                int era = source[i];
                if (era >= 0 && era < NodeWar.Backend.CatalogIds.EraCount && era > result[target]) result[target] = era;
            }
            return result;
        }

        public LoadoutData ToLoadout()
        {
            // Decide from the stored pair before alias migration pads the district deck.
            bool high = NodeWar.Backend.LoadoutCapacityPolicy.IsHighShape(
                suitIDs == null ? 0 : suitIDs.Length, nodeIDs == null ? 0 : nodeIDs.Length);
            return LoadoutData.Normalized(new LoadoutData
            {
                suitIDs = suitIDs,
                districtIDs = NodeWar.Backend.DistrictMigration.Deck(nodeIDs, high ? 5 : 2),
                suitEras = suitEras,
                districtEras = MigrateDistrictEras(districtEras),
                skinIDs = skinIDs
            });
        }
    }
}
