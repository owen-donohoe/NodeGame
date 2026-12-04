using System.Collections.Generic;
using System.Threading.Tasks;

using Unity.Services.CloudCode;

namespace NodeWar.Backend
{
    public sealed class UgsMatchHistoryService : IMatchHistoryService
    {
        public async Task<List<MatchHistoryEntry>> GetAsync()
        {
            await GameServices.EnsureReadyAsync();
            return await CloudCodeService.Instance.CallModuleEndpointAsync<List<MatchHistoryEntry>>(
                BackendServices.CloudModule, "GetMatchHistory");
        }
    }
}
