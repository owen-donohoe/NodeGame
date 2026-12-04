using NodeWar.Contracts;
namespace NodeWar.Core
{
    internal sealed class LocalEmoteChannel : IEmoteChannel
    {
        public void Send(EmoteType emote) { }

        public event System.Action<int, EmoteType> EmoteReceived
        {
            add { }
            remove { }
        }
    }
}
