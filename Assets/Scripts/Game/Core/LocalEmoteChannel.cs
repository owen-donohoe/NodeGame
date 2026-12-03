using NodeWar.Contracts;
namespace NodeWar.Core
{
    public class LocalEmoteChannel : IEmoteChannel
    {
        public void Send(EmoteType emote) { }

        public event System.Action<int, EmoteType> EmoteReceived
        {
            add { }
            remove { }
        }
    }
}
