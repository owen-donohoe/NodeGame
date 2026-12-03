using System;
using NodeWar.Simulation;

namespace NodeWar.Network
{
    /// <summary>
    /// Ticks a match with no peer. Commands apply in buffer order, so both players'
    /// commands interleave; the match log records that order.
    /// </summary>
    public sealed class LocalTickDriver : ITickDriver
    {
        private const int HashInterval = 50;

        private readonly SimulationState state;
        private readonly InputBuffer buffer;
        private readonly Action beforeEachTick;
        private readonly float tickInterval;
        private readonly TickEventLog tickEvents = new TickEventLog();

        private float accumulator;
        private bool paused = true;

        public LocalTickDriver(SimulationState state, InputBuffer buffer, int ticksPerSecond, Action beforeEachTick)
        {
            if (ticksPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            this.beforeEachTick = beforeEachTick ?? throw new ArgumentNullException(nameof(beforeEachTick));
            tickInterval = 1f / ticksPerSecond;
        }

        public float TickAlpha => accumulator / tickInterval;

        public event Action<TickEventLog> TickSimulated;
        public event Action<int, GameCommand[]> CommandsApplied;
        public event Action<int, int> HashComputed;

        public void Unpause(float time, float realTime) => paused = false;

        public void Advance(float time, float realTime, float deltaTime, float unscaledDeltaTime)
        {
            if (paused || state.gameOver) return;

            accumulator += deltaTime;
            while (accumulator >= tickInterval)
            {
                beforeEachTick();
                tickEvents.Clear();

                GameCommand[] commands = buffer.DrainCommands();
                if (commands.Length > 0) CommandsApplied?.Invoke(state.tickCount, commands);
                for (int i = 0; i < commands.Length; i++)
                    CommandProcessor.ProcessCommand(state, commands[i], tickEvents);

                GameSimulation.SimulateTick(state, tickEvents);

                if (state.tickCount % HashInterval == 0)
                    HashComputed?.Invoke(state.tickCount, SimulationStateHasher.ComputeHash(state));

                accumulator -= tickInterval;
                TickSimulated?.Invoke(tickEvents);
            }
        }
    }
}
