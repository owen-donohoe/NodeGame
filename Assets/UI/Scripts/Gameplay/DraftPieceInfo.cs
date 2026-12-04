using NodeWar.Simulation;
using NodeWar.Lobby;

namespace NodeWar.UI
{
    public static class DraftPieceInfo
    {
        public static string DistrictID(DistrictType type)
        {
            return NodeWar.Contracts.LoadoutIds.LobbyIdForDistrict(type);
        }
        public static string DisplayName(DistrictType type, DistrictDefinition[] definitions)
        {
            if (type == DistrictType.Village) return NodeWar.View.DistrictFallback.Describe(type).Name;
            string id = DistrictID(type);

            if (definitions != null)
            {
                for (int i = 0; i < definitions.Length; i++)
                {
                    if (definitions[i] == null) continue;
                    if (definitions[i].districtID != id) continue;
                    if (string.IsNullOrEmpty(definitions[i].displayName)) break;

                    return definitions[i].displayName;
                }
            }

            return NodeWar.View.DistrictFallback.Describe(type).Name ?? "Unknown district";
        }

        // The single letter on the tile. First letter of the display name, so
        // it follows whatever the definition says rather than the enum - a
        // renamed district gets a matching monogram for free.
        public static string Monogram(string displayName)
        {
            foreach (DistrictType type in System.Enum.GetValues(typeof(DistrictType)))
            {
                if (!DistrictRoster.IsActive(type)) continue;
                var descriptor = NodeWar.View.DistrictFallback.Describe(type);
                if (descriptor.Name == displayName) return descriptor.Monogram;
            }
            if (string.IsNullOrEmpty(displayName)) return "?";
            return displayName.Substring(0, 1).ToUpperInvariant();
        }
        public static string TintClass(DistrictType type)
        {
            return "ui-tile-tint--" + ItemTint.IndexFor(DistrictID(type));
        }
    }
}
