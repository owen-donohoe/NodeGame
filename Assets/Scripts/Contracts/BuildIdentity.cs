namespace NodeWar.Contracts
{
    /// <summary>What a build is, for deciding whether two builds may play each other.</summary>
    public struct BuildIdentity
    {
        public ushort protocol;
        public ushort sim;
        public int content;

        public BuildIdentity(ushort protocol, ushort sim, int content)
        {
            this.protocol = protocol;
            this.sim = sim;
            this.content = content;
        }
    }
}
