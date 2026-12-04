using System.Collections.Generic;

namespace NodeWar.Backend
{
    /// <summary>Protected Cloud Save records use field names as persisted keys; never rename fields.</summary>
    public sealed class PlayerState
    {
        public RatingRecord Rating;
        public RankRecord Rank;
        public InventoryRecord Inventory;
        public HistoryRecord History;
        public ActiveMatchRecord ActiveMatch;
        public DisciplineRecord Discipline;
        public WalletRecord Wallet;
        public ProfileRecord Profile;
    }

    /// <summary>The registry reserves (NameNorm, Tag); this record determines the handle owner.</summary>
    public sealed class ProfileRecord
    {
        public int Version = 1;
        /// <summary>As the player typed it: 3-16 of A-Z a-z 0-9 - _.</summary>
        public string Name;
        /// <summary>1-4 of A-Z 0-9, upper case.</summary>
        public string Tag;
        /// <summary>Name lowercased; the uniqueness key with Tag.</summary>
        public string NameNorm;
        /// <summary>Server time of the last free rename, Unix seconds. 0 means never.</summary>
        public long LastFreeRenameUnixSeconds;
    }

    /// <summary>Hidden Glicko-2 rating. Never shown to the player.</summary>
    public sealed class RatingRecord
    {
        public double R;
        public double Rd;
        public double Sigma;

        /// <summary>Server time of the last rated match, Unix seconds. 0 means never.</summary>
        public long LastMatchUnixSeconds;

        /// <summary>Settlement idempotency retains 200 IDs independently of the 20-entry display history.</summary>
        public List<string> SettledMatchIds;
    }

    /// <summary>Visible rank: RR and the arena it places the player in.</summary>
    public sealed class RankRecord
    {
        public int RR;
        public int Arena;
        public int HighestArena;
    }

    /// <summary>Stable catalog IDs; equipped entries are keyed by base ID independently of draft slots.</summary>
    public sealed class InventoryRecord
    {
        public List<string> OwnedVariants;
        public List<string> OwnedSkins;
        // Obsolete stored fields: retained for compatibility, never read by equip logic.
        public string[] EquippedSuitIDs;
        public string[] EquippedNodeIDs;
        public EquippedRecord Equipped;
    }

    public sealed class EquippedRecord
    {
        public Dictionary<string, string> Variants; // baseId -> variantId
        public Dictionary<string, string> Skins; // baseId -> skinId
    }

    /// <summary>Most recent match IDs, newest first.</summary>
    public sealed class HistoryRecord
    {
        public List<string> MatchIds;
        public LastLoadout LastLoadout;
        public PlayerStats Stats = new PlayerStats();
        public List<HistorySummary> Summaries = new List<HistorySummary>();
    }

    /// <summary>Lobby IDs from the most recently settled verified log, in chosen order.</summary>
    public sealed class LastLoadout
    {
        public string[] SuitIds;
        public string[] DistrictIds;
    }

    public sealed class HistorySummary
    {
        public string MatchId;
        public string OpponentId;
        public string OpponentName;
        public string OpponentTag;
        public bool Won;
        public int RRDelta;
        public int Arena;
        public long CreatedUnix;
    }

    public sealed class ActiveMatchRecord
    {
        public string matchId;
        public long expiresUnixSeconds;
    }

    /// <summary>Disconnect strikes and recent non-reports, written separately from settlement.</summary>
    public sealed class DisciplineRecord
    {
        public int Level;
        public long LastStrikeUnixSeconds;
        public long LastDecayUnixSeconds;
        public long BlockedUntilUnixSeconds;
        public List<long> NonReports = new List<long>();
        public List<string> StruckMatchIds = new List<string>();
    }

    /// <summary>Server-only ledger writes use a separate lock from settlement.</summary>
    public sealed class WalletRecord
    {
        public int Version = WalletLedger.CurrentVersion;
        public long Coins;
        public long Premium;

        /// <summary>Newest last, capped at WalletLedger.RecentLimit. Also the idempotency guard.</summary>
        public List<WalletTransaction> Recent = new List<WalletTransaction>();
    }

    /// <summary>One grant or spend. Amounts are signed: negative spends.</summary>
    public sealed class WalletTransaction
    {
        /// <summary>The caller's request ID; a repeat is applied once.</summary>
        public string Id;
        /// <summary>Why, for support and audit: "admin:...", "rename", "crate", ...</summary>
        public string Reason;
        public long Coins;
        public long Premium;
        public long AtUnixSeconds;
    }

    /// <summary>The Cloud Save key each record is stored under. Never rename one.</summary>
    public static class PlayerStateKeys
    {
        public const string Rating = "rating";
        public const string Rank = "rank";
        public const string Inventory = "inventory";
        public const string History = "history";
        public const string ActiveMatch = "activeMatch";
        public const string Wallet = "wallet";
        public const string Profile = "profile";
        public const string Discipline = "discipline";

        // The four state records; claims are independent of settlement writes.
        public static readonly string[] All = { Rating, Rank, Inventory, History };
    }
}
