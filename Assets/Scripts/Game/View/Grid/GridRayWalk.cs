using System;

namespace NodeWar.View
{
    internal static class GridRayWalk
    {
        public static bool TryPick(int width, int height, float[] tops,
            double x, double y, double z, double dx, double dy, double dz, out int tile)
        {
            tile = -1;
            if (dy >= 0 || y < 0) return false;
            double enter = 0;
            double waterHit = -y / dy;
            double exit = waterHit;
            if (!ClipAxis(x, dx, width, ref enter, ref exit) ||
                !ClipAxis(z, dz, height, ref enter, ref exit))
                return false;

            int col = EntryCell(x + dx * enter, dx, width);
            int row = EntryCell(z + dz * enter, dz, height);
            int stepX = Math.Sign(dx);
            int stepZ = Math.Sign(dz);
            double nextX = Boundary(x, dx, col, stepX);
            double nextZ = Boundary(z, dz, row, stepZ);
            double strideX = dx == 0 ? double.PositiveInfinity : 1 / Math.Abs(dx);
            double strideZ = dz == 0 ? double.PositiveInfinity : 1 / Math.Abs(dz);

            while ((uint)col < (uint)width && (uint)row < (uint)height && enter <= exit)
            {
                int index = row * width + col;
                double hit = (tops[index] - y) / dy;
                double next = Math.Min(nextX, nextZ);
                if (tops[index] > 0 && hit >= enter && hit <= Math.Min(exit, next))
                {
                    tile = index;
                    return true;
                }

                if (next > exit) break;
                enter = next;
                if (nextX == next)
                {
                    col += stepX;
                    nextX += strideX;
                }
                if (nextZ == next)
                {
                    row += stepZ;
                    nextZ += strideZ;
                }
            }

            double waterX = x + dx * waterHit;
            double waterZ = z + dz * waterHit;
            if (waterX < 0 || waterX >= width || waterZ < 0 || waterZ >= height) return false;

            int waterTile = (int)waterZ * width + (int)waterX;
            if (tops[waterTile] > 0) return false;
            tile = waterTile;
            return true;
        }

        private static bool ClipAxis(double origin, double direction, int size, ref double enter, ref double exit)
        {
            if (direction == 0) return origin >= 0 && origin < size;

            double a = -origin / direction;
            double b = (size - origin) / direction;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }

        private static int EntryCell(double position, double direction, int size)
        {
            int cell = (int)Math.Floor(position);
            if (direction < 0 && cell == position) cell--;
            return Math.Max(0, Math.Min(cell, size - 1));
        }

        private static double Boundary(double origin, double direction, int cell, int step) =>
            step == 0 ? double.PositiveInfinity : (cell + (step > 0 ? 1 : 0) - origin) / direction;
    }
}
