using System.Collections.Generic;

namespace NodeWar.Simulation
{
    public sealed class InputBuffer : ICommandSink
    {
        private List<GameCommand> pendingCommands;

        public InputBuffer()
        {
            pendingCommands = new List<GameCommand>();
        }

        public void EnqueueCommand(GameCommand command)
        {
            pendingCommands.Add(command);
        }

        /// <summary>Returns pending commands in enqueue order and empties the buffer.</summary>
        public GameCommand[] DrainCommands()
        {
            if (pendingCommands.Count == 0)
                return new GameCommand[0];

            GameCommand[] result = pendingCommands.ToArray();
            pendingCommands.Clear();
            return result;
        }
    }
}
