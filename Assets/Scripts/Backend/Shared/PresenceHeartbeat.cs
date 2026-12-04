using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    /// <summary>Keeps ranked presence fresh to prevent mid-match claims; terminal server answers raise Decided.</summary>
    public sealed class PresenceHeartbeat
    {
        public const double IntervalSeconds = 4;
        public const double UrgentIntervalSeconds = 1;

        private readonly IRankedMatchService service;
        private readonly string matchId;
        private double lastAt = double.NegativeInfinity;
        private bool inFlight;
        private bool stopped;
        private int failures;

        /// <summary>Polls every second while diagnosing a dropped connection.</summary>
        public bool Urgent { get; set; }

        /// <summary>Enough calls in a row have failed that the dropped connection is ours.</summary>
        public bool Unreachable { get; private set; }

        /// <summary>The server has already ended this match.</summary>
        public event Action<MatchResultView> Decided;

        /// <summary>Raised only when <see cref="Unreachable"/> flips.</summary>
        public event Action<bool> ReachabilityChanged;

        public PresenceHeartbeat(IRankedMatchService service, string matchId)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("matchId must not be blank.", nameof(matchId));
            this.matchId = matchId;
        }

        public void Tick(double now)
        {
            double interval = Urgent ? UrgentIntervalSeconds : IntervalSeconds;
            if (stopped || inFlight || now - lastAt < interval) return;
            lastAt = now;
            _ = BeatAsync();
        }

        public void ProbeNow(double now)
        {
            if (stopped || inFlight) return;
            lastAt = now;
            _ = BeatAsync();
        }

        /// <summary>The match is over on this side; later answers are dropped.</summary>
        public void Stop() => stopped = true;

        private void SetUnreachable(bool value)
        {
            if (Unreachable == value) return;
            Unreachable = value;
            ReachabilityChanged?.Invoke(value);
        }

        private async Task BeatAsync()
        {
            inFlight = true;
            PresenceResult answer;
            try { answer = await service.PresenceAsync(matchId, false); }
            catch (Exception)
            {
                inFlight = false;
                if (stopped) return;
                if (++failures >= DisconnectHold.ReconnectingAfterFailures) SetUnreachable(true);
                return;
            }
            inFlight = false;
            if (stopped) return;
            failures = 0;
            SetUnreachable(false);
            if (DisconnectHold.IsTerminal(answer?.result))
            {
                stopped = true;
                Decided?.Invoke(answer.result);
            }
        }
    }
}
