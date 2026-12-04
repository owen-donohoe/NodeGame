using System;
using System.IO;

namespace NodeWar.Grid
{
    // Little-endian int32 fields: magic (NWGR), version, id length (-1 = null),
    // UTF-16 code units as uint16, width, height, terrain length (-1 = null), levels,
    // link cap, draft count, home count and (seat,team,type,x,z), neutral count and (type,x,z).
    public static class GridMapFormat
    {
        public const int Version = 1;
        private const int Magic = 0x5247574e;
        public static byte[] Write(GridMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(Magic);
            w.Write(map.Version);
            w.Write(map.Id == null ? -1 : map.Id.Length);
            if (map.Id != null)
            {
                for (int i = 0; i < map.Id.Length; i++)
                {
                    w.Write((ushort)map.Id[i]);
                }
            }

            w.Write(map.Width);
            w.Write(map.Height);
            w.Write(map.Terrain == null ? -1 : map.Terrain.Length);
            if (map.Terrain != null)
            {
                for (int i = 0; i < map.Terrain.Length; i++)
                {
                    w.Write(map.Terrain[i]);
                }
            }

            w.Write(map.MaxLinkTiles);
            w.Write(map.DraftPlacementsPerSeat);
            w.Write(map.Homes == null ? -1 : map.Homes.Length);
            if (map.Homes != null)
            {
                for (int i = 0; i < map.Homes.Length; i++)
                {
                    Home h = map.Homes[i];
                    w.Write(h.Seat);
                    w.Write(h.Team);
                    w.Write(h.TypeId);
                    w.Write(h.X);
                    w.Write(h.Z);
                }
            }

            w.Write(map.Neutrals == null ? -1 : map.Neutrals.Length);
            if (map.Neutrals != null)
            {
                for (int i = 0; i < map.Neutrals.Length; i++)
                {
                    NeutralDistrict n = map.Neutrals[i];
                    w.Write(n.TypeId);
                    w.Write(n.X);
                    w.Write(n.Z);
                }
            }

            return stream.ToArray();
        }

        public static bool TryRead(byte[] bytes, GridRules rules, out GridMap map, out string error)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            map = null;
            error = null;
            if (bytes == null)
            {
                error = "Null bytes.";
                return false;
            }

            try
            {
                using var stream = new MemoryStream(bytes, false);
                using var r = new BinaryReader(stream);
                Require(r.ReadInt32() == Magic, "Wrong magic.");
                var result = new GridMap
                {
                    Version = r.ReadInt32()
                };
                Require(result.Version == Version, "Wrong version.");
                int count = r.ReadInt32();
                Require(count >= -1 && count <= 64, "Id too long.");
                if (count >= 0)
                {
                    var chars = new char[count];
                    for (int i = 0; i < count; i++)
                    {
                        chars[i] = (char)r.ReadUInt16();
                    }

                    result.Id = new string (chars);
                }

                result.Width = r.ReadInt32();
                result.Height = r.ReadInt32();
                Require(result.Width >= 1 && result.Width <= 64 && result.Height >= 1 && result.Height <= 64, "Invalid size.");
                count = r.ReadInt32();
                Require(count == result.Width * result.Height, "Invalid terrain length.");
                result.Terrain = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int level = r.ReadInt32();
                    Require(level >= TerrainLevel.Ocean && level <= TerrainLevel.MaxLand, "Invalid terrain.");
                    result.Terrain[i] = level;
                }

                result.MaxLinkTiles = r.ReadInt32();
                Require(result.MaxLinkTiles >= 0 && result.MaxLinkTiles <= 64, "Invalid link cap.");
                result.DraftPlacementsPerSeat = r.ReadInt32();
                count = r.ReadInt32();
                Require(count >= 1 && count <= result.Terrain.Length && count <= (stream.Length - stream.Position) / 20, "Invalid homes.");
                result.Homes = new Home[count];
                var seats = new bool[count];
                for (int i = 0; i < count; i++)
                {
                    var h = new Home
                    {
                        Seat = r.ReadInt32(),
                        Team = r.ReadInt32(),
                        TypeId = r.ReadInt32(),
                        X = r.ReadInt32(),
                        Z = r.ReadInt32()
                    };
                    Require(h.Seat >= 0 && h.Seat < count && !seats[h.Seat], "Invalid seats.");
                    seats[h.Seat] = true;
                    Require(h.Team >= 0, "Negative team.");
                    Require(rules.HasLayout(h.TypeId), "Unknown type.");
                    result.Homes[i] = h;
                }

                count = r.ReadInt32();
                Require(count >= -1 && count <= result.Terrain.Length && count <= (stream.Length - stream.Position) / 12, "Invalid neutrals.");
                if (count >= 0)
                {
                    result.Neutrals = new NeutralDistrict[count];
                    for (int i = 0; i < count; i++)
                    {
                        var n = new NeutralDistrict
                        {
                            TypeId = r.ReadInt32(),
                            X = r.ReadInt32(),
                            Z = r.ReadInt32()
                        };
                        Require(rules.HasLayout(n.TypeId), "Unknown type.");
                        result.Neutrals[i] = n;
                    }
                }

                Require(stream.Position == stream.Length, "Trailing bytes.");
                GridBoard.Create(result, rules);
                map = result;
                return true;
            }
            catch (EndOfStreamException)
            {
                error = "Truncated bytes.";
            }
            catch (InvalidOperationException ex)
            {
                error = ex.Message;
            }

            return false;
        }

        private static void Require(bool valid, string error)
        {
            if (!valid)
            {
                throw new InvalidOperationException(error);
            }
        }
    }
}
