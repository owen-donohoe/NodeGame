namespace NodeWar.Simulation
{
    public interface ICommandSink
    {
        void EnqueueCommand(GameCommand command);
    }
}
