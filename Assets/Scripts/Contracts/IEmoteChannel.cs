namespace NodeWar.Contracts
{
    public interface IEmoteChannel
    {
        void Send(EmoteType emote);
        event System.Action<int, EmoteType> EmoteReceived;
    }
}
