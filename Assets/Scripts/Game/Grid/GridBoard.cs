using System;
using System.Collections.Generic;

namespace NodeWar.Grid
{
    public sealed class GridBoard : IGridTerrain
    {
        private readonly int[] heights, districtLayer;
        private readonly List<PlacedDistrict> districts = new List<PlacedDistrict>();
        public GridMap Map { get; }
        public GridRules Rules { get; }
        public int Width => Map.Width;
        public int Height => Map.Height;

        public int HeightAt(int tile) => heights[tile];
        public int DistrictAt(int tile) => districtLayer[tile];
        public int DistrictCount => districts.Count;

        public PlacedDistrict District(int id) => districts[id];
        public NeighbourGraph Graph { get; private set; }

        private GridBoard(GridMap map, GridRules rules)
        {
            Map = new GridMap
            {
                Version = map.Version,
                Id = map.Id,
                Width = map.Width,
                Height = map.Height,
                Terrain = (int[])map.Terrain.Clone(),
                MaxLinkTiles = map.MaxLinkTiles,
                DraftPlacementsPerSeat = map.DraftPlacementsPerSeat,
                Homes = (Home[])map.Homes.Clone(),
                Neutrals = map.Neutrals == null ? null : (NeutralDistrict[])map.Neutrals.Clone()
            };
            Rules = rules;
            heights = (int[])map.Terrain.Clone();
            districtLayer = new int[heights.Length];
            for (int i = 0; i < districtLayer.Length; i++)
            {
                districtLayer[i] = -1;
            }
        }

        private GridBoard(GridBoard source)
        {
            Map = source.Map;
            Rules = source.Rules;
            heights = (int[])source.heights.Clone();
            districtLayer = (int[])source.districtLayer.Clone();
            districts.AddRange(source.districts);
        }

        public static GridBoard Create(GridMap map, GridRules rules)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (map.Version != GridMapFormat.Version || map.Width < 1 || map.Width > 64 || map.Height < 1 || map.Height > 64 || map.Terrain == null || map.Terrain.Length != map.Width * map.Height || map.Homes == null || map.Homes.Length < 1 || map.MaxLinkTiles < 0 || map.MaxLinkTiles > 64 || (map.Id != null && map.Id.Length > 64))
            {
                throw new InvalidOperationException("Invalid map shape.");
            }

            for (int i = 0; i < map.Terrain.Length; i++)
            {
                if (map.Terrain[i] < TerrainLevel.Ocean || map.Terrain[i] > TerrainLevel.MaxLand)
                {
                    throw new InvalidOperationException("Invalid terrain.");
                }
            }

            var homes = new Home[map.Homes.Length];
            var seen = new bool[homes.Length];
            for (int i = 0; i < homes.Length; i++)
            {
                Home h = map.Homes[i];
                if (h.Seat < 0 || h.Seat >= homes.Length || seen[h.Seat] || h.Team < 0)
                {
                    throw new InvalidOperationException("Invalid seats or teams.");
                }

                homes[h.Seat] = h;
                seen[h.Seat] = true;
            }

            var board = new GridBoard(map, rules);
            // Authored districts seed the graph; requiring a link before seeding would reject the first home.
            for (int i = 0; i < homes.Length; i++)
            {
                board.AddInitial(i, homes[i].TypeId, homes[i].X, homes[i].Z);
            }

            if (map.Neutrals != null)
            {
                for (int i = 0; i < map.Neutrals.Length; i++)
                {
                    NeutralDistrict n = map.Neutrals[i];
                    board.AddInitial(-1, n.TypeId, n.X, n.Z);
                }
            }

            for (int i = 0; i < board.DistrictCount; i++)
            {
                if (!board.HasOpenDoor(i))
                {
                    throw new InvalidOperationException(PlacementRefusal.NoOpenDoor.ToString());
                }
            }

            board.Graph = NeighbourGraph.Build(board);
            if (board.DistrictCount >= 2)
            {
                for (int id = 0; id < board.DistrictCount; id++)
                {
                    if (board.Graph.NeighbourCount(id) == 0)
                    {
                        throw new InvalidOperationException($"{PlacementRefusal.NoLink}: district {id}.");
                    }
                }

                bool[] reachable = board.Graph.Reachable(0);
                for (int seat = 1; seat < homes.Length; seat++)
                {
                    if (!reachable[seat])
                    {
                        throw new InvalidOperationException($"{PlacementRefusal.CutsHome}: seats 0 and {seat}.");
                    }
                }
            }

            return board;
        }

        private void AddInitial(int seat, int typeId, int x, int z)
        {
            PlacementRefusal refusal = CheckBody(typeId, x, z);
            if (refusal != PlacementRefusal.None)
            {
                throw new InvalidOperationException(refusal.ToString());
            }

            Apply(seat, typeId, x, z);
        }

        private PlacementRefusal CheckBody(int typeId, int x, int z)
        {
            DistrictLayout layout = Rules.Layout(typeId);
            if (x < 0 || z < 0 || layout.Width > Width || layout.Height > Height || x > Width - layout.Width || z > Height - layout.Height)
            {
                return PlacementRefusal.OffMap;
            }

            for (int dz = 0; dz < layout.Height; dz++)
            {
                for (int dx = 0; dx < layout.Width; dx++)
                {
                    int level = heights[(z + dz) * Width + x + dx];
                    bool valid = layout.Terrain == AllowedTerrain.Land ? TerrainLevel.IsLand(level) : layout.Terrain == AllowedTerrain.Lake ? level == TerrainLevel.Lake : level >= TerrainLevel.Lake;
                    if (!valid)
                    {
                        return PlacementRefusal.BadTerrain;
                    }
                }
            }

            for (int dz = 0; dz < layout.Height; dz++)
            {
                for (int dx = 0; dx < layout.Width; dx++)
                {
                    if (districtLayer[(z + dz) * Width + x + dx] >= 0)
                    {
                        return PlacementRefusal.Overlap;
                    }
                }
            }

            return PlacementRefusal.None;
        }

        public PlacementRefusal Check(int seat, int typeId, int x, int z)
        {
            if (seat < -1 || seat >= Map.Homes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(seat));
            }

            PlacementRefusal refusal = CheckBody(typeId, x, z);
            if (refusal != PlacementRefusal.None)
            {
                return refusal;
            }

            var trial = new GridBoard(this);
            trial.Apply(seat, typeId, x, z);
            int id = DistrictCount;
            if (!trial.HasOpenDoor(id))
            {
                return PlacementRefusal.NoOpenDoor;
            }

            trial.Graph = NeighbourGraph.Build(trial);
            if (trial.Graph.NeighbourCount(id) == 0)
            {
                return PlacementRefusal.NoLink;
            }

            for (int home = 0; home < Map.Homes.Length; home++)
            {
                bool[] before = Graph.Reachable(home), after = trial.Graph.Reachable(home);
                for (int i = 0; i < DistrictCount; i++)
                {
                    if (before[i] && !after[i])
                    {
                        return PlacementRefusal.CutsHome;
                    }
                }
            }

            return PlacementRefusal.None;
        }

        public int Place(int seat, int typeId, int x, int z)
        {
            PlacementRefusal refusal = Check(seat, typeId, x, z);
            if (refusal != PlacementRefusal.None)
            {
                throw new InvalidOperationException(refusal.ToString());
            }

            int id = DistrictCount;
            Apply(seat, typeId, x, z);
            Graph = NeighbourGraph.Build(this);
            return id;
        }

        private void Apply(int seat, int typeId, int x, int z)
        {
            DistrictLayout layout = Rules.Layout(typeId);
            var counts = new int[TerrainLevel.MaxLand + 1];
            for (int dz = 0; dz < layout.Height; dz++)
            {
                for (int dx = 0; dx < layout.Width; dx++)
                {
                    int level = heights[(z + dz) * Width + x + dx];
                    if (TerrainLevel.IsLand(level))
                    {
                        counts[level]++;
                    }
                }
            }

            int mode = 0;
            for (int level = 1; level < counts.Length; level++)
            {
                if (counts[level] > counts[mode])
                {
                    mode = level;
                }
            }

            int id = DistrictCount;
            for (int dz = 0; dz < layout.Height; dz++)
            {
                for (int dx = 0; dx < layout.Width; dx++)
                {
                    int tile = (z + dz) * Width + x + dx;
                    if (TerrainLevel.IsLand(heights[tile]))
                    {
                        heights[tile] = mode;
                    }

                    districtLayer[tile] = id;
                }
            }

            districts.Add(new PlacedDistrict { Id = id, OwnerSeat = seat, TypeId = typeId, X = x, Z = z });
        }

        internal bool Free(int tile) => districtLayer[tile] == -1 && TerrainLevel.IsWalkable(heights[tile]);
        internal bool Door(int tile)
        {
            int id = districtLayer[tile];
            if (id < 0)
            {
                return false;
            }

            PlacedDistrict d = District(id);
            return Rules.Layout(d.TypeId).IsDoor(tile % Width - d.X, tile / Width - d.Z);
        }

        internal bool OpenDoor(int tile, int id)
        {
            if (districtLayer[tile] != id || !Door(tile))
            {
                return false;
            }

            int x = tile % Width, z = tile / Width;
            return OpenOutside(x, z + 1, id) || OpenOutside(x + 1, z, id) || OpenOutside(x, z - 1, id) || OpenOutside(x - 1, z, id);
        }

        private bool OpenOutside(int x, int z, int id)
        {
            if (x < 0 || x >= Width || z < 0 || z >= Height)
            {
                return false;
            }

            int tile = z * Width + x;
            return districtLayer[tile] != id && (Free(tile) || Door(tile));
        }

        private bool HasOpenDoor(int id)
        {
            PlacedDistrict d = District(id);
            DistrictLayout layout = Rules.Layout(d.TypeId);
            for (int dz = 0; dz < layout.Height; dz++)
            {
                for (int dx = 0; dx < layout.Width; dx++)
                {
                    if (OpenDoor((d.Z + dz) * Width + d.X + dx, id))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
