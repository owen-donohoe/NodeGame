namespace NodeWar.Backend
{
    /// <summary>Values are persisted; never reorder or remove members.</summary>
    public enum MatchRecordState { Open, Pending, Settled, Void, Disputed }

    /// <summary>Null state means refusal before reaching a match record.</summary>
    public sealed class MatchReportingResult
    {
        public MatchRecordState? state;
        public string message;
        public PlayerState playerState;
    }

    /// <summary>Outcome fields are null unless state is Settled.</summary>
    public sealed class MatchHistoryEntry
    {
        public string matchId;
        public string opponentPlayerId;
        public string OpponentName;
        public string OpponentTag;
        public MatchRecordState state;
        public long createdUnixSeconds;
        public bool? won;
        public int? rrDelta;
        public int? arenaAfter;
    }
}
