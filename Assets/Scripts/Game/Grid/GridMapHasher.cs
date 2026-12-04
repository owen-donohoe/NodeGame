using System;

namespace NodeWar.Grid
{
    public static class GridMapHasher
    {
        public static int Hash(GridMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            int h = unchecked((int)2166136261u);
            h = Mix(h, map.Version);
            h = Mix(h, map.Id == null ? -1 : map.Id.Length);
            if (map.Id != null)
            {
                for (int i = 0; i < map.Id.Length; i++)
                {
                    h = Mix(h, map.Id[i]);
                }
            }

            h = Mix(h, map.Width);
            h = Mix(h, map.Height);
            h = Mix(h, map.Terrain == null ? -1 : map.Terrain.Length);
            if (map.Terrain != null)
            {
                for (int i = 0; i < map.Terrain.Length; i++)
                {
                    h = Mix(h, map.Terrain[i]);
                }
            }

            h = Mix(h, map.MaxLinkTiles);
            h = Mix(h, map.DraftPlacementsPerSeat);
            h = Mix(h, map.Homes == null ? -1 : map.Homes.Length);
            if (map.Homes != null)
            {
                for (int i = 0; i < map.Homes.Length; i++)
                {
                    Home p = map.Homes[i];
                    h = Mix(h, p.Seat);
                    h = Mix(h, p.Team);
                    h = Mix(h, p.TypeId);
                    h = Mix(h, p.X);
                    h = Mix(h, p.Z);
                }
            }

            h = Mix(h, map.Neutrals == null ? -1 : map.Neutrals.Length);
            if (map.Neutrals != null)
            {
                for (int i = 0; i < map.Neutrals.Length; i++)
                {
                    NeutralDistrict p = map.Neutrals[i];
                    h = Mix(h, p.TypeId);
                    h = Mix(h, p.X);
                    h = Mix(h, p.Z);
                }
            }

            return h;
        }

        internal static int Mix(int h, int value)
        {
            unchecked
            {
                return (h ^ value) * 16777619;
            }
        }
    }
}
