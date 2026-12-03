namespace NodeWar.Contracts
{
    /// <summary>What a build is, for deciding whether two builds may play each other.</summary>
    public readonly struct BuildIdentity
    {
        public readonly ushort protocol;
        public readonly ushort sim;
        public readonly int content;

        public BuildIdentity(ushort protocol, ushort sim, int content)
        {
            this.protocol = protocol;
            this.sim = sim;
            this.content = content;
        }
    }
}
