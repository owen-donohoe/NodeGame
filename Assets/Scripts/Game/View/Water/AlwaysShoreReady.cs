namespace NodeWar.View
{
    /// <summary>For water with no board beneath it, such as the lobby stage.</summary>
    public sealed class AlwaysShoreReady : IShoreReadiness
    {
        public static readonly AlwaysShoreReady Instance = new AlwaysShoreReady();

        private AlwaysShoreReady() { }

        public bool ShoreReady => true;
    }
}
