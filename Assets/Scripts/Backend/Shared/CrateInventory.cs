using System;
using System.Collections.Generic;

namespace NodeWar.Backend
{
    public enum CrateSize
    {
        Small,
        Medium
    }

    public enum CrateRewardKind
    {
        Coins,
        Premium,
        District,
        Suit,
        Skin
    }

    /// <summary>Id identifies items; Amount is currency quantity or one for an item.</summary>
    public readonly struct CrateReward
    {
        public readonly CrateRewardKind Kind;
        public readonly string Id;
        public readonly int Amount;

        public CrateReward(CrateRewardKind kind, string id, int amount)
        {
            Kind = kind;
            Id = id ?? string.Empty;
            Amount = amount;
        }
    }

    /// <summary>Local crate inventory has no server authority.</summary>
    public interface ICrateInventory
    {
        int Count(CrateSize size);

        /// <summary>Progress toward the next earned crate, 0 to 1.</summary>
        float NextProgress { get; }

        CrateSize NextSize { get; }

        event Action Changed;

        /// <summary>Removes one crate and returns its rewards, or false if none is held.</summary>
        bool TryOpen(CrateSize size, out IReadOnlyList<CrateReward> rewards);
    }
}
