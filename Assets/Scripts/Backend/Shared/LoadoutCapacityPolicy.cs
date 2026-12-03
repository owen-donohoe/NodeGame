using NodeWar.Contracts;
namespace NodeWar.Backend
{
    /// <summary>
    /// Complete loadout capacities and fixed items at each arena (era) index.
    /// Integer-only, so the Shared assembly and Cloud Code need no lobby types;
    /// deck completeness lives in LoadoutRules, beside LoadoutData.
    /// </summary>
    public static class LoadoutCapacityPolicy
    {
        public static int SuitCapacity(int arena) => LoadoutShapePolicy.SuitCapacity(arena);
        public static int DistrictCapacity(int arena) => LoadoutShapePolicy.DistrictCapacity(arena);
        public static string[] DefaultSuits() => LoadoutShapePolicy.DefaultSuits();
        public static string[] DefaultDistricts() => LoadoutShapePolicy.DefaultDistricts();
        public static string[] LockedSuits(int arena) => LoadoutShapePolicy.LockedSuits(arena);
        public static string[] LockedDistricts(int arena) => LoadoutShapePolicy.LockedDistricts(arena);
        public static bool IsBaseUsable(string baseId, int arena) =>
            ContentTable.DebutEra(baseId) >= 0 && ContentTable.DebutEra(baseId) <= arena;

        public static bool IsVariantUsable(string baseId, string id, int arena) =>
            IsBaseUsable(baseId, arena) && (SuitTree.IsTreeSuit(baseId)
                ? SuitTree.IsAvailable(id, arena)
                : CatalogIds.TryParseVariant(id, out string parsed, out int era) && parsed == baseId && era <= arena);
        public static bool IsLowShape(int suits, int districts) => LoadoutShapePolicy.IsLowShape(suits, districts);
        public static bool IsHighShape(int suits, int districts) => LoadoutShapePolicy.IsHighShape(suits, districts);
    }
}
