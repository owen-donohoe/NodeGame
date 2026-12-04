namespace NodeWar.Grid
{
    public readonly struct Link
    {
        private readonly int[] route;
        public readonly int A, B, DoorA, DoorB, Cost;
        public int Tiles => RouteLength;
        public int RouteLength => route == null ? 0 : route.Length;
        public int RouteTile(int i) => route[i];

        internal Link(int a, int b, int doorA, int doorB, int cost, int[] route)
        {
            A = a;
            B = b;
            DoorA = doorA;
            DoorB = doorB;
            Cost = cost;
            this.route = route;
        }
    }
}
