namespace NodeWar.Contracts
{
    /// <summary>Lets views interpolate without knowing which tick driver is active.</summary>
    public interface ITickProvider
    {
        float TickAlpha { get; }

        /// <summary>Raised after each tick; subscribers must copy retained entries because the driver reuses the log.</summary>
        event System.Action<NodeWar.Simulation.TickEventLog> TickSimulated;
    }
}
