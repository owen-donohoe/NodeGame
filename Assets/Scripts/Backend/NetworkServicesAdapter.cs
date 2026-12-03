using System.Threading.Tasks;
using NodeWar.Contracts;

namespace NodeWar.Backend
{
    public sealed class NetworkServicesAdapter : INetworkServices
    {
        public Task EnsureReadyAsync() => GameServices.EnsureReadyAsync();
        public void SetSimulatedOffline(bool offline) => BackendServices.SimulatedOffline = offline;
    }
}
