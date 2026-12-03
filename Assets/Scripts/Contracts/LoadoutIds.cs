using NodeWar.Backend;
using NodeWar.Simulation;

namespace NodeWar.Contracts
{
    public static class LoadoutIds
    {
        public static int SourceType(string id)
        {
            for (int type = 1; type < CatalogKeys.DistrictTableLength; type++)
            {
                if (id == CatalogKeys.DistrictLobbyId(type) || id == CatalogKeys.DistrictBase(type)) return type;
                for (int era = 0; era < CatalogIds.EraCount; era++)
                    if (id == CatalogIds.Variant(CatalogKeys.DistrictBase(type), era)) return type;
            }
            return 0;
        }

        public static string LobbyIdForSuit(SuitType type) => CatalogKeys.SuitLobbyId((int)type) ?? "";
        public static string LobbyIdForDistrict(DistrictType type) => CatalogKeys.DistrictLobbyId((int)type) ?? "";
    }
}
