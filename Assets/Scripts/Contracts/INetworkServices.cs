namespace NodeWar.Contracts
{
    public interface INetworkServices
    {
        System.Threading.Tasks.Task EnsureReadyAsync();
        void SetSimulatedOffline(bool offline);
    }
}
