namespace NodeWar.Input
{
    public enum GestureTargetKind
    {
        None = 0,
        Villager = 1,
        Node = 2
    }
    public readonly struct GestureTarget
    {
        public readonly GestureTargetKind kind;
        public readonly int id;

        public GestureTarget(GestureTargetKind kind, int id)
        {
            this.kind = kind;
            this.id = id;
        }

        public static GestureTarget None()
        {
            return new GestureTarget(GestureTargetKind.None, -1);
        }

        public override string ToString()
        {
            return kind == GestureTargetKind.None ? "None" : kind + "(" + id + ")";
        }
    }
}
