using NodeWar.Backend;

namespace NodeWar.Lobby
{
    /// <summary>Adapts the launcher to ranked rendezvous while its owner pumps Update.</summary>
    public sealed class MatchLauncherConnection : IRankedConnection
    {
        private const float WaitForOpponentSeconds = 22f;
        private const float HandshakeSeconds = 15f;

        private readonly MatchLauncher launcher;

        internal MatchLauncherConnection(MatchLauncher launcher, bool rated = true)
        {
            this.launcher = launcher ?? throw new System.ArgumentNullException(nameof(launcher));
            launcher.RatedMatch = rated;
        }

        public void Host(string matchId, string[] playerIds)
        {
            launcher.HostRanked(matchId, playerIds, WaitForOpponentSeconds, HandshakeSeconds);
        }

        public void Join(string matchId, string[] playerIds, string joinCode)
        {
            launcher.JoinRanked(matchId, playerIds, joinCode, HandshakeSeconds);
        }

        public RankedConnectionPhase Phase
        {
            get
            {
                switch (launcher.CurrentPhase)
                {
                    case MatchLauncher.Phase.CreatingRoom: return RankedConnectionPhase.CreatingRoom;
                    case MatchLauncher.Phase.WaitingForOpponent: return RankedConnectionPhase.WaitingForOpponent;
                    case MatchLauncher.Phase.Connecting: return RankedConnectionPhase.Connecting;
                    case MatchLauncher.Phase.Connected: return RankedConnectionPhase.Connected;
                    case MatchLauncher.Phase.Failed: return RankedConnectionPhase.Failed;
                    default: return RankedConnectionPhase.Idle;
                }
            }
        }

        /// <summary>Only the host's code, and only once the room exists.</summary>
        public string JoinCode
        {
            get
            {
                return launcher.CurrentPhase == MatchLauncher.Phase.WaitingForOpponent ? launcher.JoinCode : null;
            }
        }

        public string FailureMessage
        {
            get { return launcher.CurrentPhase == MatchLauncher.Phase.Failed ? launcher.FailureMessage ?? "" : ""; }
        }

        public void Cancel()
        {
            launcher.Cancel();
        }
    }
}
