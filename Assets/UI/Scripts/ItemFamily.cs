namespace NodeWar.Lobby
{
    /// <summary>Maps item IDs to card shape families; unknown districts use the neutral square family.</summary>
    public static class ItemFamily
    {
        public enum Family
        {
            Round,
            Square,
            Triangle,
            Combat
        }

        private static readonly string[] RoundDistricts = { "node_farm", "node_mine", "node_forge", "node_market", "node_village", "node_town", "node_infirmary" };
        private static readonly string[] SquareDistricts = { "node_pier", "node_fortress" };
        private static readonly string[] TriangleDistricts = { "node_barracks" };

        public static Family ForDistrict(string districtID)
        {
            if (Contains(RoundDistricts, districtID)) return Family.Round;
            if (Contains(TriangleDistricts, districtID)) return Family.Triangle;
            if (Contains(SquareDistricts, districtID)) return Family.Square;
            return Family.Square;
        }

        /// <summary>The note under a district card's name.</summary>
        public static string NoteFor(Family family)
        {
            switch (family)
            {
                case Family.Round: return "Produces";
                case Family.Triangle: return "Strikes";
                case Family.Combat: return "Combat";
                default: return "Holds";
            }
        }

        /// <summary>The USS class that colours a card's art for this family.</summary>
        public static string ClassFor(Family family)
        {
            switch (family)
            {
                case Family.Round: return "lb-art--round";
                case Family.Triangle: return "lb-art--triangle";
                case Family.Combat: return "lb-art--combat";
                default: return "lb-art--square";
            }
        }

        /// <summary>Card order within a grid: round, square, triangle.</summary>
        public static int SortKey(Family family)
        {
            switch (family)
            {
                case Family.Round: return 0;
                case Family.Square: return 1;
                case Family.Triangle: return 2;
                default: return 3;
            }
        }

        private static bool Contains(string[] ids, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] == id) return true;
            return false;
        }
    }
}
