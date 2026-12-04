using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    public enum RankedResultPhase
    {
        /// <summary>Asking the server; the logs are still arriving.</summary>
        Confirming,
        Settled,
        Void,
        Disputed,
        /// <summary>No answer within the tracking window; the match will settle or void later.</summary>
        StillWaiting,
        /// <summary>The server could not be reached; the log upload retries from the lobby.</summary>
        Offline,
        /// <summary>The server refused to say (not in the match, no record).</summary>
        Unavailable
    }

    public sealed class RankedResultStatus
    {
        public RankedResultPhase Phase;
        public string Headline;
        public string Detail;

        /// <summary>The server's answer when Settled, otherwise null.</summary>
        public MatchResultView Result;

        public static RankedResultStatus For(RankedResultPhase phase, MatchResultView result = null)
        {
            var status = new RankedResultStatus { Phase = phase, Result = result };
            switch (phase)
            {
                case RankedResultPhase.Confirming:
                    status.Headline = "Confirming the result…";
                    status.Detail = "";
                    break;
                case RankedResultPhase.Settled:
                    int delta = result?.rrDelta ?? 0;
                    status.Headline = (delta >= 0 ? "+" : "−") + Math.Abs(delta) + " RR";
                    status.Detail = SettledDetail(result);
                    break;
                case RankedResultPhase.Void:
                    status.Headline = "Match voided";
                    status.Detail = "No rating change.";
                    break;
                case RankedResultPhase.Disputed:
                    status.Headline = "Result disputed";
                    status.Detail = "The two results did not match. No rating change.";
                    break;
                case RankedResultPhase.StillWaiting:
                    status.Headline = "Waiting for your opponent's result";
                    status.Detail = "It will appear in Match history.";
                    break;
                case RankedResultPhase.Offline:
                    status.Headline = "Couldn't reach the server";
                    status.Detail = "Your result will be sent when you're back online.";
                    break;
                default:
                    status.Headline = "Result unavailable";
                    status.Detail = string.IsNullOrEmpty(result?.message) ? "" : result.message;
                    break;
            }
            return status;
        }

        private static string SettledDetail(MatchResultView result)
        {
            int arena = Clamp(result?.arenaAfter ?? 0, 0, RankTable.Names.Count - 1);
            string name = RankTable.Names[arena];
            if (result != null && result.promoted) return "Promoted to " + name;
            if (result != null && result.demoted) return "Dropped to " + name;
            return name + " · " + (result?.rrAfter ?? 0) + " RR";
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }

    /// <summary>Polls after upload because the first report usually leaves settlement pending.</summary>
    public sealed class RankedResultTracker
    {
        public const double PollIntervalSeconds = 2.0;
        public const double TrackSeconds = 40.0;
        public const int MaxConsecutiveFailures = 3;

        private readonly IRankedMatchService service;

        private string matchId;
        private double startedAt;
        private double lastPollAt;
        private bool inFlight;
        private int failures;
        private int generation;

        public RankedResultStatus Current { get; private set; }

        /// <summary>True until the result is final or tracking gives up.</summary>
        public bool IsActive { get; private set; }

        public event Action<RankedResultStatus> Changed;

        public RankedResultTracker(IRankedMatchService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>Starts following a match. The first poll goes out on the next Tick.</summary>
        public void Start(string matchId, double nowSeconds)
        {
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("matchId must not be blank.", nameof(matchId));
            generation++;
            this.matchId = matchId;
            startedAt = nowSeconds;
            lastPollAt = double.NegativeInfinity;
            inFlight = false;
            failures = 0;
            IsActive = true;
            Publish(RankedResultStatus.For(RankedResultPhase.Confirming));
        }

        /// <summary>Stops without a final state, e.g. when the player leaves the end card.</summary>
        public void Stop()
        {
            generation++;
            IsActive = false;
        }

        public void Tick(double nowSeconds)
        {
            if (!IsActive) return;
            // The deadline holds even while a call hangs: a stalled request
            // must not leave the card on "Confirming" for good.
            if (nowSeconds - startedAt >= TrackSeconds)
            {
                generation++;
                inFlight = false;
                Finish(RankedResultStatus.For(RankedResultPhase.StillWaiting));
                return;
            }
            if (inFlight || nowSeconds - lastPollAt < PollIntervalSeconds) return;

            lastPollAt = nowSeconds;
            _ = PollAsync(generation);
        }

        private async Task PollAsync(int attempt)
        {
            inFlight = true;
            MatchResultView result;
            try
            {
                result = await service.GetResultAsync(matchId);
            }
            catch (Exception)
            {
                if (attempt != generation) return;
                inFlight = false;
                if (++failures >= MaxConsecutiveFailures)
                    Finish(RankedResultStatus.For(RankedResultPhase.Offline));
                return;
            }

            if (attempt != generation) return;
            inFlight = false;
            failures = 0;

            if (result?.state == null)
            {
                Finish(RankedResultStatus.For(RankedResultPhase.Unavailable, result));
                return;
            }
            switch (result.state.Value)
            {
                case MatchRecordState.Settled:
                    Finish(RankedResultStatus.For(RankedResultPhase.Settled, result));
                    break;
                case MatchRecordState.Void:
                    Finish(RankedResultStatus.For(RankedResultPhase.Void, result));
                    break;
                case MatchRecordState.Disputed:
                    Finish(RankedResultStatus.For(RankedResultPhase.Disputed, result));
                    break;
                default:
                    break;
            }
        }

        private void Finish(RankedResultStatus status)
        {
            IsActive = false;
            Publish(status);
        }

        private void Publish(RankedResultStatus status)
        {
            Current = status;
            Changed?.Invoke(status);
        }
    }
}
