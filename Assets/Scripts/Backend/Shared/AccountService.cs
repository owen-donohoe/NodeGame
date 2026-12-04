using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    public enum AccountStatus
    {
        /// <summary>Not signed in at all. Only between a sign-out and the next sign-in.</summary>
        SignedOut,

        /// <summary>Anonymous. Progress lives on this device only and dies with a reinstall.</summary>
        Guest,

        /// <summary>Linked to a Unity Player Account. The same player on any device.</summary>
        Linked
    }

    public sealed class AccountInfo
    {
        public AccountStatus Status;

        /// <summary>The UGS Player ID. Null when signed out.</summary>
        public string PlayerId;

        /// <summary>The UGS player name, or null if none has been fetched.</summary>
        public string DisplayName;
    }

    public enum LinkResult
    {
        Linked,

        /// <summary>The player closed or cancelled the Unity sign-in.</summary>
        Cancelled,

        /// <summary>The Unity account belongs to another player; switching abandons the guest without merging progress.</summary>
        AlreadyLinkedElsewhere,

        Failed
    }

    /// <summary>Account operations may refuse or fail; callers display the returned identity.</summary>
    public interface IAccountService
    {
        AccountInfo Current { get; }

        /// <summary>Raised on the calling context whenever <see cref="Current"/> changes.</summary>
        event Action<AccountInfo> Changed;

        /// <summary>Signs in as whoever this device last was (a new guest the first time).</summary>
        Task<AccountInfo> EnsureSignedInAsync();

        /// <summary>Links a guest to Unity Player Accounts so current progress follows the account.</summary>
        Task<LinkResult> LinkAsync();

        /// <summary>Switches after a link conflict, abandoning the current guest.</summary>
        Task<AccountInfo> SwitchToLinkedAccountAsync();

        /// <summary>Signs in to an existing account, abandoning any current guest.</summary>
        Task<LinkResult> SignInWithAccountAsync();

        /// <summary>Clears cached credentials so the next launch cannot resume this account.</summary>
        Task SignOutAsync();
    }

    public sealed class LocalAccountService : IAccountService
    {
        public const string LocalDisplayName = "LocalPlayer";

        private const string GuestId = "local-guest";
        private const string OtherPlayerId = "local-linked-elsewhere";

        public bool SimulateConflict;

        public AccountInfo Current { get; private set; } = new AccountInfo { Status = AccountStatus.SignedOut };

        public event Action<AccountInfo> Changed;

        public Task<AccountInfo> EnsureSignedInAsync()
        {
            if (Current.Status == AccountStatus.SignedOut)
                Set(AccountStatus.Guest, GuestId, null);
            return Task.FromResult(Current);
        }

        public Task<LinkResult> LinkAsync()
        {
            if (Current.Status != AccountStatus.Guest)
                return Task.FromResult(LinkResult.Failed);
            if (SimulateConflict)
                return Task.FromResult(LinkResult.AlreadyLinkedElsewhere);
            Set(AccountStatus.Linked, Current.PlayerId, LocalDisplayName);
            return Task.FromResult(LinkResult.Linked);
        }

        public Task<AccountInfo> SwitchToLinkedAccountAsync()
        {
            Set(AccountStatus.Linked, OtherPlayerId, LocalDisplayName);
            return Task.FromResult(Current);
        }

        public Task<LinkResult> SignInWithAccountAsync()
        {
            if (Current.Status == AccountStatus.Linked)
                return Task.FromResult(LinkResult.Failed);
            Set(AccountStatus.Linked, OtherPlayerId, LocalDisplayName);
            return Task.FromResult(LinkResult.Linked);
        }

        public Task SignOutAsync()
        {
            Set(AccountStatus.SignedOut, null, null);
            return Task.CompletedTask;
        }

        private void Set(AccountStatus status, string playerId, string displayName)
        {
            Current = new AccountInfo { Status = status, PlayerId = playerId, DisplayName = displayName };
            Changed?.Invoke(Current);
        }
    }

    public static class LinkPromptPolicy
    {
        public static bool ShouldPrompt(AccountInfo account, PlayerState state, bool alreadyShown)
        {
            if (alreadyShown || account == null || account.Status != AccountStatus.Guest || state == null)
                return false;
            return HasProgress(state);
        }

        /// <summary>Starter variants and default skins do not count as earned progress.</summary>
        public static bool HasProgress(PlayerState state)
        {
            bool played = state.History?.MatchIds != null && state.History.MatchIds.Count > 0;
            return played || HasEarnedItem(state.Inventory);
        }

        private static bool HasEarnedItem(InventoryRecord inventory)
        {
            if (inventory == null) return false;
            if (inventory.OwnedVariants != null)
                foreach (string id in inventory.OwnedVariants)
                    if (!CatalogIds.TryParseVariant(id, out _, out int era) || era > 0) return true;
            if (inventory.OwnedSkins != null)
                foreach (string id in inventory.OwnedSkins)
                    if (!CatalogIds.TryParseSkin(id, out string baseId) || id != CatalogIds.DefaultSkin(baseId)) return true;
            return false;
        }
    }
}
