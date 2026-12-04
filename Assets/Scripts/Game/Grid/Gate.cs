namespace NodeWar.Grid
{
    public enum AllowedTerrain
    {
        Land,
        Lake,
        Either
    }

    public enum GateAccess
    {
        Anyone,
        OwnerOnly
    }

    public readonly struct Gate
    {
        public readonly int Dx, Dz;
        public readonly GateAccess Access;
        public Gate(int dx, int dz, GateAccess access = GateAccess.Anyone)
        {
            Dx = dx;
            Dz = dz;
            Access = access;
        }
    }
}
