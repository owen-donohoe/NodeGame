namespace NodeWar.Backend
{
    /// <summary>Explicit keys keep persisted IDs stable when simulation enum names change.</summary>
    public static class CatalogKeys
    {
        private static readonly string[] SuitKeys =
        {
            null, "farmer", "miner", "warrior", "smelter", "guardian", "scout",
            "berserker", "medic", "merchant", "acolyte", "watcher"
        };

        // Core (5) retains its persisted key but has no catalog base.
        private static readonly string[] DistrictKeys =
        {
            null, "farm", "mine", "village", "barracks", "core", "forge",
            "camp", "shrine", "arsenal", "sanctuary", "watchtower", "rampart", "market", "pier", "town", "infirmary", "fortress", "storehouse", "workshop"
        };

        /// <summary>The active catalog district numbers, ascending. Historical keys remain available for decoding.</summary>
        public static readonly int[] CatalogDistrictTypes = { 1, 2, 3, 4, 6, 14, 15, 16, 17, 18, 19 };

        /// <summary>One past the highest suit number with a key.</summary>
        public static int SuitTableLength => SuitKeys.Length;

        /// <summary>One past the highest district number with a key.</summary>
        public static int DistrictTableLength => DistrictKeys.Length;

        public static string SuitKey(int type) => type > 0 && type < SuitKeys.Length ? SuitKeys[type] : null;
        public static string DistrictKey(int type) => type > 0 && type < DistrictKeys.Length ? DistrictKeys[type] : null;

        /// <summary>"suit.warrior", or null for a number with no key.</summary>
        public static string SuitBase(int type) { string key = SuitKey(type); return key == null ? null : "suit." + key; }

        /// <summary>"district.rampart", or null for a number with no key.</summary>
        public static string DistrictBase(int type) { string key = DistrictKey(type); return key == null ? null : "district." + key; }

        /// <summary>"suit_warrior", the lobby's ID for the item, or null for a number with no key.</summary>
        public static string SuitLobbyId(int type) { string key = SuitKey(type); return key == null ? null : "suit_" + key; }

        /// <summary>"node_rampart", the lobby's frozen ID for the district, or null for a number with no key.</summary>
        public static string DistrictLobbyId(int type) { string key = DistrictKey(type); return key == null ? null : "node_" + key; }
    }
}
