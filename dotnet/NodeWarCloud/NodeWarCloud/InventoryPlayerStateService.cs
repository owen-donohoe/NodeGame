using System.Threading.Tasks;
using NodeWar.Backend;

namespace NodeWar.Cloud
{
    public sealed class InventoryPlayerStateService : IPlayerStateService, IInventoryService
    {
        private const int RetryLimit = 3;

        private readonly ILockedPlayerRecordStore store;
        private readonly InventoryRules rules;

        public InventoryPlayerStateService(ILockedPlayerRecordStore store, InventoryRules rules)
        {
            this.store = store;
            this.rules = rules;
        }

        public async Task<PlayerState> GetAsync()
        {
            for (int attempt = 0; ; attempt++)
            {
                var (state, inventoryLock) = await store.ReadInventoryLockedAsync();
                state ??= new PlayerState();
                // Shared defaults migrate saved inventory before canonical grants and clamp.
                var changed = PlayerStateLogic.ApplyDefaults(state, rules.GrantDefaults);
                if (changed.Rating == null && changed.Rank == null && changed.Inventory == null && changed.History == null &&
                    changed.Discipline == null && changed.Wallet == null)
                    return state;
                try
                {
                    await store.WriteDefaultsLockedAsync(changed, inventoryLock);
                    // Separately created records may have been created by a concurrent call; keep the stored one.
                    if (changed.Discipline != null) state.Discipline = changed.Discipline;
                    if (changed.Wallet != null) state.Wallet = changed.Wallet;
                    return state;
                }
                // Re-read and re-apply: a settlement may have granted items or
                // clamped equipment since this read. Never replay a stale inventory.
                catch (RecordConflictException) when (attempt + 1 < RetryLimit) { }
            }
        }

        public async Task<PlayerState> EquipAsync(EquippedRecord changes)
        {
            // Do not get-or-create here: an invalid request must not cause even a defaults write.
            // A conflict revalidates against fresh state: a concurrent demotion can
            // make a previously valid change illegal.
            for (int attempt = 0; ; attempt++)
            {
                var (state, inventoryLock) = await store.ReadInventoryLockedAsync();
                // Rules stage migration on a detached copy; refusal causes no migration write.
                if (!rules.Equip(state, changes)) return state;
                try
                {
                    await store.WriteInventoryLockedAsync(state.Inventory, inventoryLock);
                    return state;
                }
                catch (RecordConflictException) when (attempt + 1 < RetryLimit) { }
            }
        }
    }
}
