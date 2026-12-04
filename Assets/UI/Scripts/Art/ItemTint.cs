namespace NodeWar.Lobby
{
    // Stable identity colours must survive process restarts; string.GetHashCode does not.
    public static class ItemTint
    {
        // Keep this palette size aligned with the tint tokens and USS classes.
        public const int Count = 8;

        public static int IndexFor(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return 0;

            // FNV-1a, 32-bit. Unchecked because the whole point is that the
            // multiply wraps.
            unchecked
            {
                uint hash = 2166136261u;

                for (int i = 0; i < itemID.Length; i++)
                {
                    hash ^= itemID[i];
                    hash *= 16777619u;
                }

                return (int)(hash % Count);
            }
        }

        public static string ClassFor(string itemID)
        {
            return "ui-tile-tint--" + IndexFor(itemID);
        }

        public static string SkinKey(string itemID, string skinID) => itemID + "/" + skinID;

        public static string SkinBadge(string skinID)
        {
            int dot = skinID == null ? -1 : skinID.LastIndexOf('.');
            return MonogramFor(null, dot >= 0 ? skinID.Substring(dot + 1) : skinID);
        }

        public static string MonogramFor(string displayName, string itemID)
        {
            string source = !string.IsNullOrEmpty(displayName) ? displayName : itemID;

            if (string.IsNullOrEmpty(source)) return "-";

            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (char.IsLetterOrDigit(c))
                    return char.ToUpperInvariant(c).ToString();
            }

            return "-";
        }
    }
}
