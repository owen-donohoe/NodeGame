using System;
using System.Collections.Generic;

namespace NodeWar.Grid
{
    public sealed class NeighbourGraph
    {
        private readonly Link[] links;
        private readonly int[][] neighbours;
        public int LinkCount => links.Length;

        public Link GetLink(int index) => links[index];
        public int NeighbourCount(int district) => neighbours[district].Length;
        public int Neighbour(int district, int index) => neighbours[district][index];
        private NeighbourGraph(List<Link> sortedLinks, int count)
        {
            links = sortedLinks.ToArray();
            neighbours = new int[count][];
            var sizes = new int[count];
            for (int i = 0; i < links.Length; i++)
            {
                sizes[links[i].A]++;
                sizes[links[i].B]++;
            }

            for (int i = 0; i < count; i++)
            {
                neighbours[i] = new int[sizes[i]];
            }

            Array.Clear(sizes, 0, sizes.Length);
            // Pair order (A,B) appends lower neighbours before higher neighbours for every district.
            for (int i = 0; i < links.Length; i++)
            {
                Link l = links[i];
                neighbours[l.A][sizes[l.A]++] = l.B;
                neighbours[l.B][sizes[l.B]++] = l.A;
            }
        }

        public int LinkIndex(int a, int b)
        {
            if (a > b)
            {
                int swap = a;
                a = b;
                b = swap;
            }

            int lo = 0, hi = links.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                Link l = links[mid];
                if (l.A == a && l.B == b)
                {
                    return mid;
                }

                if (l.A < a || (l.A == a && l.B < b))
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return -1;
        }

        internal bool[] Reachable(int start)
        {
            var seen = new bool[neighbours.Length];
            var queue = new int[seen.Length];
            int head = 0, tail = 0;
            seen[start] = true;
            queue[tail++] = start;
            while (head < tail)
            {
                int id = queue[head++];
                for (int i = 0; i < neighbours[id].Length; i++)
                {
                    int next = neighbours[id][i];
                    if (!seen[next])
                    {
                        seen[next] = true;
                        queue[tail++] = next;
                    }
                }
            }

            return seen;
        }

        internal static NeighbourGraph Build(GridBoard board)
        {
            var links = new List<Link>();
            int size = board.Width * board.Height, count = board.DistrictCount;
            var distance = new int[size];
            var previous = new int[size];
            var source = new int[size];
            var settled = new bool[size];
            var best = new Link[count];
            var heap = new MinHeap();
            int[] dx =
            {
                0,
                1,
                1,
                1,
                0,
                -1,
                -1,
                -1
            };
            int[] dz =
            {
                1,
                1,
                0,
                -1,
                -1,
                -1,
                0,
                1
            };
            for (int a = 0; a < count; a++)
            {
                heap.Clear();
                for (int tile = 0; tile < size; tile++)
                {
                    distance[tile] = int.MaxValue;
                    previous[tile] = -1;
                    source[tile] = -1;
                    settled[tile] = false;
                }

                for (int b = 0; b < count; b++)
                {
                    best[b] = new Link(0, 0, 0, 0, int.MaxValue, null);
                }

                for (int tile = 0; tile < size; tile++)
                {
                    if (board.OpenDoor(tile, a))
                    {
                        distance[tile] = 0;
                        source[tile] = tile;
                        heap.Push(tile, 0);
                    }
                }

                while (heap.Count > 0)
                {
                    Entry entry = heap.Pop();
                    int tile = entry.Tile;
                    if (settled[tile] || entry.Cost != distance[tile])
                    {
                        continue;
                    }

                    settled[tile] = true;
                    int x = tile % board.Width, z = tile / board.Width;
                    for (int direction = 0; direction < 8; direction++)
                    {
                        int nx = x + dx[direction], nz = z + dz[direction];
                        if (nx < 0 || nx >= board.Width || nz < 0 || nz >= board.Height)
                        {
                            continue;
                        }

                        int next = nz * board.Width + nx, target = board.DistrictAt(next);
                        if (target == a || (target >= 0 ? !board.Door(next) : !board.Free(next)))
                        {
                            continue;
                        }

                        bool diagonal = dx[direction] != 0 && dz[direction] != 0;
                        if (diagonal && (!Corner(board, z * board.Width + nx, a, target) || !Corner(board, nz * board.Width + x, a, target)))
                        {
                            continue;
                        }

                        int cost = entry.Cost + (diagonal ? 14 : 10);
                        if (target >= 0)
                        {
                            if (target <= a)
                            {
                                continue;
                            }

                            Link old = best[target];
                            if (cost > old.Cost || (cost == old.Cost && (next > old.DoorB || (next == old.DoorB && source[tile] >= old.DoorA))))
                            {
                                continue;
                            }

                            int length = 0;
                            for (int p = tile; previous[p] >= 0; p = previous[p])
                            {
                                length++;
                            }

                            var route = new int[length];
                            int cursor = tile;
                            for (int i = length - 1; i >= 0; i--)
                            {
                                route[i] = cursor;
                                cursor = previous[cursor];
                            }

                            best[target] = new Link(a, target, source[tile], next, cost, route);
                        }
                        else if (cost < distance[next])
                        {
                            distance[next] = cost;
                            previous[next] = tile;
                            source[next] = source[tile];
                            heap.Push(next, cost);
                        }
                    }
                }

                for (int b = a + 1; b < count; b++)
                {
                    if (best[b].Cost != int.MaxValue && best[b].Tiles <= board.Map.MaxLinkTiles)
                    {
                        links.Add(best[b]);
                    }
                }
            }

            return new NeighbourGraph(links, count);
        }

        private static bool Corner(GridBoard board, int tile, int a, int b)
        {
            if (board.Free(tile))
            {
                return true;
            }

            int id = board.DistrictAt(tile);
            return id >= 0 && (id == a || id == b) && (!board.Rules.Layout(board.District(id).TypeId).BlocksMovement || board.Door(tile));
        }

        private readonly struct Entry
        {
            internal readonly int Tile, Cost;
            internal Entry(int tile, int cost)
            {
                Tile = tile;
                Cost = cost;
            }
        }

        private sealed class MinHeap
        {
            private readonly List<Entry> entries = new List<Entry>();
            internal int Count => entries.Count;

            internal void Clear() => entries.Clear();
            private static bool Less(Entry a, Entry b) => a.Cost < b.Cost || (a.Cost == b.Cost && a.Tile < b.Tile);
            internal void Push(int tile, int cost)
            {
                var entry = new Entry(tile, cost);
                int index = entries.Count;
                entries.Add(entry);
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (!Less(entry, entries[parent]))
                    {
                        break;
                    }

                    entries[index] = entries[parent];
                    index = parent;
                }

                entries[index] = entry;
            }

            internal Entry Pop()
            {
                Entry first = entries[0], last = entries[entries.Count - 1];
                entries.RemoveAt(entries.Count - 1);
                if (entries.Count == 0)
                {
                    return first;
                }

                int index = 0;
                while (index * 2 + 1 < entries.Count)
                {
                    int child = index * 2 + 1;
                    if (child + 1 < entries.Count && Less(entries[child + 1], entries[child]))
                    {
                        child++;
                    }

                    if (!Less(entries[child], last))
                    {
                        break;
                    }

                    entries[index] = entries[child];
                    index = child;
                }

                entries[index] = last;
                return first;
            }
        }
    }
}
