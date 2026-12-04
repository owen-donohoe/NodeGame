using System;

namespace NodeWar.Grid
{
    public static class GridBoardHasher
    {
        public static int Hash(GridBoard board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            int h = unchecked((int)2166136261u);
            h = GridMapHasher.Mix(h, GridMapHasher.Hash(board.Map));
            int length = board.Width * board.Height;
            h = GridMapHasher.Mix(h, length);
            for (int i = 0; i < length; i++)
            {
                h = GridMapHasher.Mix(h, board.HeightAt(i));
            }

            h = GridMapHasher.Mix(h, length);
            for (int i = 0; i < length; i++)
            {
                h = GridMapHasher.Mix(h, board.DistrictAt(i));
            }

            h = GridMapHasher.Mix(h, board.DistrictCount);
            for (int i = 0; i < board.DistrictCount; i++)
            {
                PlacedDistrict d = board.District(i);
                h = GridMapHasher.Mix(h, d.Id);
                h = GridMapHasher.Mix(h, d.TypeId);
                h = GridMapHasher.Mix(h, d.X);
                h = GridMapHasher.Mix(h, d.Z);
                h = GridMapHasher.Mix(h, d.OwnerSeat);
            }

            h = GridMapHasher.Mix(h, board.Graph.LinkCount);
            for (int i = 0; i < board.Graph.LinkCount; i++)
            {
                Link l = board.Graph.GetLink(i);
                h = GridMapHasher.Mix(h, l.A);
                h = GridMapHasher.Mix(h, l.B);
                h = GridMapHasher.Mix(h, l.DoorA);
                h = GridMapHasher.Mix(h, l.DoorB);
                h = GridMapHasher.Mix(h, l.Cost);
                h = GridMapHasher.Mix(h, l.Tiles);
                h = GridMapHasher.Mix(h, l.RouteLength);
                for (int j = 0; j < l.RouteLength; j++)
                {
                    h = GridMapHasher.Mix(h, l.RouteTile(j));
                }
            }

            return h;
        }
    }
}
