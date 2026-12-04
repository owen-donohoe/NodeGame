using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    public interface IHandleService
    {
        Task<PlayerState> SetHandleAsync(string name, string tag, string requestId);
    }

    public static class HandleDisplay
    {
        public static string Display(ProfileRecord profile, string fallback) =>
            profile != null ? profile.Name + "#" + profile.Tag : fallback;

        public static string Display(string name, string tag, string fallback) =>
            string.IsNullOrEmpty(name) ? fallback : name + (string.IsNullOrEmpty(tag) ? "" : "#" + tag);

        /// <summary>Compact headers keep the tag and cap only the name, by visible character.</summary>
        public static string Constrained(string handle)
        {
            if (string.IsNullOrEmpty(handle)) return handle;
            int hash = handle.LastIndexOf('#');
            string name = hash < 0 ? handle : handle.Substring(0, hash);
            int[] characters = System.Globalization.StringInfo.ParseCombiningCharacters(name);
            return characters.Length <= 16 ? handle
                : name.Substring(0, characters[16]) + "\u2026" + (hash < 0 ? "" : handle.Substring(hash));
        }

        public static string FirstRunName(string localName)
        {
            var name = new System.Text.StringBuilder();
            foreach (char c in localName ?? "")
            {
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-')
                    name.Append(c);
                if (name.Length == 16) break;
            }
            if (name.Length < 3) name.Append("Player");
            return name.ToString();
        }
    }

    public interface IPlayerStateService
    {
        /// <summary>The player's whole state, created on the server on first call.</summary>
        Task<PlayerState> GetAsync();
    }

    public sealed class LocalPlayerStateService : IPlayerStateService
    {
        private readonly IPlayerRecordStore store;
        private readonly Func<PlayerState, bool> updateInventory;

        public LocalPlayerStateService() : this(new InMemoryPlayerRecordStore()) { }

        public LocalPlayerStateService(IPlayerRecordStore store, Func<PlayerState, bool> updateInventory = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.updateInventory = updateInventory;
        }

        public Task<PlayerState> GetAsync()
        {
            return PlayerStateLogic.GetOrCreateAsync(store, updateInventory);
        }
    }

    /// <summary>Reads share stored record objects; callers must not mutate them outside state logic.</summary>
    public sealed class InMemoryPlayerRecordStore : IPlayerRecordStore
    {
        private readonly PlayerState records = new PlayerState();

        public int WriteCount { get; private set; }

        public Task<PlayerState> ReadAsync()
        {
            return Task.FromResult(new PlayerState
            {
                Rating = records.Rating,
                Rank = records.Rank,
                Inventory = records.Inventory,
                History = records.History,
                Discipline = records.Discipline,
                Wallet = records.Wallet,
                Profile = records.Profile
            });
        }

        public Task WriteAsync(PlayerState written)
        {
            WriteCount++;
            if (written.Rating != null) records.Rating = written.Rating;
            if (written.Rank != null) records.Rank = written.Rank;
            if (written.Inventory != null) records.Inventory = written.Inventory;
            if (written.History != null) records.History = written.History;
            if (written.Discipline != null) records.Discipline = written.Discipline;
            if (written.Wallet != null) records.Wallet = written.Wallet;
            if (written.Profile != null) records.Profile = written.Profile;
            return Task.CompletedTask;
        }
    }
}
