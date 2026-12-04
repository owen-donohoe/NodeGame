using System.Collections.Generic;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    /// <summary>Returns the caller's authoritative ranked history, newest first; calls may fail.</summary>
    public interface IMatchHistoryService
    {
        Task<List<MatchHistoryEntry>> GetAsync();
    }

    public sealed class LocalMatchHistoryService : IMatchHistoryService
    {
        public List<MatchHistoryEntry> Entries { get; set; } = new List<MatchHistoryEntry>();

        public Task<List<MatchHistoryEntry>> GetAsync()
        {
            return Task.FromResult(Entries);
        }
    }
}
