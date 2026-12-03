using System;
using NodeWar.Contracts;
using NodeWar.Simulation;

namespace NodeWar.Network
{
    public interface ITickDriver : ITickProvider
    {
        void Advance(float time, float realTime, float deltaTime, float unscaledDeltaTime);
        void Unpause(float time, float realTime);

        /// <summary>Confirmed ticks only: the commands applied, with the tick count before them.</summary>
        event Action<int, GameCommand[]> CommandsApplied;

        /// <summary>Confirmed ticks only: a desync-check hash, with the tick count it was taken after.</summary>
        event Action<int, int> HashComputed;
    }
}
