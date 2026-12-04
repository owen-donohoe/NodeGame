using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    public enum HoldStage
    {
        None,
        /// <summary>Stage 1, 0-10 s: waiting for the opponent; nobody can act.</summary>
        Waiting,
        /// <summary>Stage 2, 10-60 s: the player may claim the win (ranked) or leave (private).</summary>
        CanAct,
        /// <summary>Our own server calls fail: we are the side that dropped.</summary>
        Reconnecting,
        /// <summary>The player's claim is with the server.</summary>
        Claiming,
        /// <summary>The hold ended the match; see <see cref="HoldStatus.Ending"/>.</summary>
        Resolved
    }

    /// <summary>How a resolved hold ended the match, from this player's side.</summary>
    public enum HoldEnding
    {
        None,
        /// <summary>The opponent was gone and the server awarded the win.</summary>
        Won,
        /// <summary>The server settled it against us: we were away too long.</summary>
        Lost,
        /// <summary>Both sides were present but could not reach each other. No result.</summary>
        Voided,
        OpponentSurrendered,
        /// <summary>We had surrendered (or forfeited) this match.</summary>
        Surrendered,
        /// <summary>Private match: the opponent never came back, or we chose to leave.</summary>
        OpponentLeft,
        /// <summary>We could not reach the server for a long time and chose to leave. The server decides later.</summary>
        ConnectionLost
    }

    public sealed class HoldStatus
    {
        public HoldStage Stage;
        public HoldEnding Ending;
        public string Title = "";
        public string Line = "";

        /// <summary>The one button's label, or null when there is no button.</summary>
        public string Action;

        /// <summary>The server's result for a ranked hold that resolved, otherwise null.</summary>
        public MatchResultView Result;
    }

    /// <summary>Uses caller time for countdowns and server answers for ranked outcomes.</summary>
    public sealed class DisconnectHold
    {
        public const double ActAfterSeconds = 10;
        public const double EndAfterSeconds = 60;
        public const double PresenceIntervalSeconds = 1;
        public const double ResolveRetrySeconds = 2;
        /// <summary>Failed server calls in a row before we say the dropped connection is ours.</summary>
        public const int ReconnectingAfterFailures = 2;
        /// <summary>Offline leave ends the local hold; the server still decides the ranked result.</summary>
        public const double LeaveOfflineAfterSeconds = 90;
        /// <summary>How long a "your opponent is still here" note stays on the overlay.</summary>
        public const double NoteSeconds = 4;

        private readonly IRankedMatchService service;
        private readonly string matchId;

        private double startedAt;
        private double lastPresenceAt;
        private double lastResolveAt;
        private int failures;
        private bool inFlight;
        private bool claiming;
        // The claim's ResolveHold is actually with the server. A claim can be
        // queued behind a Presence call; only a sent one outlives a Resume.
        private bool claimSent;
        private bool resumeAfterClaim;
        private string note;
        private double noteUntil;
        private int generation;

        public HoldStatus Current { get; private set; } = new HoldStatus { Stage = HoldStage.None };

        public bool IsHolding => Current.Stage != HoldStage.None && Current.Stage != HoldStage.Resolved;

        public bool IsRanked => service != null;

        public event Action<HoldStatus> Changed;

        /// <summary>A ranked hold needs both; a private match passes neither.</summary>
        public DisconnectHold(IRankedMatchService service, string matchId)
        {
            if ((service == null) != string.IsNullOrWhiteSpace(matchId))
                throw new ArgumentException("A ranked hold needs both a service and a match ID; a private one neither.");
            this.service = service;
            this.matchId = matchId;
        }

        /// <summary>The runner stopped advancing. Starts a hold unless one is running or the match already resolved.</summary>
        public void Start(double now, bool startOffline = false)
        {
            if (IsHolding || Current.Stage == HoldStage.Resolved) return;
            generation++;
            startedAt = now;
            lastPresenceAt = double.NegativeInfinity;
            lastResolveAt = double.NegativeInfinity;
            failures = 0;
            inFlight = false;
            claiming = false;
            claimSent = false;
            resumeAfterClaim = false;
            note = null;
            // The caller already knows the server is out of reach (ranked
            // only): say so from the first frame instead of blaming the opponent.
            if (startOffline && IsRanked)
            {
                failures = ReconnectingAfterFailures;
                Publish(Status(HoldStage.Reconnecting, "Reconnecting…", "Your connection dropped.", null));
                return;
            }
            Publish(StageFor(now));
        }

        /// <summary>Honors an already-sent claim because the server may have settled the match.</summary>
        public void Resume()
        {
            if (!IsHolding) return;
            if (claimSent)
            {
                resumeAfterClaim = true;
                return;
            }
            // A claim still queued behind a Presence call was never sent: drop
            // it, or it would go out later against a match that is live again.
            StandDown();
        }

        public void Act(double now)
        {
            if (Current.Stage == HoldStage.Reconnecting && Current.Action != null)
            {
                Resolve(HoldEnding.ConnectionLost, null);
                return;
            }
            if (Current.Stage != HoldStage.CanAct) return;
            if (!IsRanked)
            {
                Resolve(HoldEnding.OpponentLeft, null);
                return;
            }
            claiming = true;
            note = null;
            Publish(Status(HoldStage.Claiming, "Claiming the win…", "", null));
            if (!inFlight) _ = ResolveAsync(generation, now);
        }

        public void Tick(double now)
        {
            if (!IsHolding) return;
            double elapsed = now - startedAt;

            if (!IsRanked)
            {
                if (elapsed >= EndAfterSeconds) Resolve(HoldEnding.OpponentLeft, null);
                else Publish(StageFor(now));
                return;
            }

            if (Current.Stage == HoldStage.Reconnecting && elapsed >= LeaveOfflineAfterSeconds && Current.Action == null)
                Publish(Status(HoldStage.Reconnecting, "Reconnecting…",
                    "Still offline. You can leave; the server will decide the match.", "Leave match"));

            if (!inFlight)
            {
                bool resolveDue = claiming || elapsed >= EndAfterSeconds;
                if (resolveDue && now - lastResolveAt >= ResolveRetrySeconds)
                    _ = ResolveAsync(generation, now);
                else if (!resolveDue && now - lastPresenceAt >= PresenceIntervalSeconds)
                    _ = PresenceAsync(generation, now);
            }

            // An answer can land synchronously and end the hold; the countdown
            // must not be published over it.
            if (!IsHolding) return;
            if (!claiming && Current.Stage != HoldStage.Reconnecting) Publish(StageFor(now));
        }

        private async Task PresenceAsync(int attempt, double now)
        {
            inFlight = true;
            lastPresenceAt = now;
            PresenceResult answer;
            try { answer = await service.PresenceAsync(matchId, true); }
            catch (Exception)
            {
                if (attempt != generation) return;
                inFlight = false;
                OnServerUnreachable();
                return;
            }
            if (attempt != generation) return;
            inFlight = false;
            OnServerAnswered(now);

            if (IsTerminal(answer?.result)) ResolveFrom(answer.result);
        }

        private async Task ResolveAsync(int attempt, double now)
        {
            inFlight = true;
            lastResolveAt = now;
            if (claiming) claimSent = true;
            ResolveHoldResult answer;
            try { answer = await service.ResolveHoldAsync(matchId); }
            catch (Exception)
            {
                if (attempt != generation) return;
                inFlight = false;
                claimSent = false;
                if (resumeAfterClaim)
                {
                    // Never reached the server; the link is back, so stand down.
                    StandDown();
                    return;
                }
                OnServerUnreachable();
                return;
            }
            if (attempt != generation) return;
            inFlight = false;
            claimSent = false;

            switch (answer?.outcome)
            {
                case HoldOutcome.Won:
                    Resolve(HoldEnding.Won, answer.result);
                    return;
                case HoldOutcome.Voided:
                    Resolve(HoldEnding.Voided, answer.result);
                    return;
                case HoldOutcome.AlreadyResolved:
                    ResolveFrom(answer.result);
                    return;
                case HoldOutcome.TooEarly:
                    // The server's hold started a moment after ours. A claim stays
                    // claimed and goes again after ResolveRetrySeconds.
                    OnServerAnswered(now);
                    return;
            }

            // OpponentPresent, or refused: keep holding. A player's claim is
            // answered with a note; the automatic one at 60 s simply retries.
            if (claiming)
            {
                claiming = false;
                if (answer?.outcome == HoldOutcome.OpponentPresent)
                {
                    note = "Your opponent is still connected. Keep waiting.";
                    noteUntil = now + NoteSeconds;
                }
                if (resumeAfterClaim)
                {
                    StandDown();
                    return;
                }
                failures = 0;
                Publish(StageFor(now));
                return;
            }
            OnServerAnswered(now);
        }

        private void OnServerAnswered(double now)
        {
            bool wasOffline = Current.Stage == HoldStage.Reconnecting;
            failures = 0;
            if (wasOffline && !claiming) Publish(StageFor(now));
        }

        private void OnServerUnreachable()
        {
            // Only on entering the stage: republishing would drop the Leave button it gains at 90 s.
            if (++failures >= ReconnectingAfterFailures && !claiming && Current.Stage != HoldStage.Reconnecting)
                Publish(Status(HoldStage.Reconnecting, "Reconnecting…", "Your connection dropped.", null));
        }

        private void StandDown()
        {
            generation++;
            inFlight = false;
            claiming = false;
            claimSent = false;
            resumeAfterClaim = false;
            Publish(new HoldStatus { Stage = HoldStage.None });
            if (IsRanked) _ = TellServerResumed();
        }

        private async Task TellServerResumed()
        {
            PresenceResult answer;
            try { answer = await service.PresenceAsync(matchId, false); }
            catch (Exception) { return; /* A stale hold on the server only shortens the next claim's wait. */ }
            // The link came back to a match the server already decided: the
            // opponent claimed it while we were away. Say so now rather than at
            // the next heartbeat. A hold started since will hear it itself.
            if (Current.Stage == HoldStage.None && IsTerminal(answer?.result)) ResolveFrom(answer.result);
        }

        private void ResolveFrom(MatchResultView result) => Resolve(EndingFor(result), result);

        public static HoldEnding EndingFor(MatchResultView result)
        {
            if (result?.state != MatchRecordState.Settled) return HoldEnding.Voided;
            bool won = result.won == true;
            return result.cause == MatchEndCause.Forfeit
                ? (won ? HoldEnding.OpponentSurrendered : HoldEnding.Surrendered)
                : (won ? HoldEnding.Won : HoldEnding.Lost);
        }

        public static bool IsTerminal(MatchResultView result) =>
            result?.state == MatchRecordState.Settled || result?.state == MatchRecordState.Void ||
            result?.state == MatchRecordState.Disputed;

        private void Resolve(HoldEnding ending, MatchResultView result)
        {
            generation++;
            inFlight = false;
            claiming = false;
            claimSent = false;
            resumeAfterClaim = false;
            Publish(new HoldStatus { Stage = HoldStage.Resolved, Ending = ending, Result = result });
        }

        private HoldStatus StageFor(double now)
        {
            double elapsed = now - startedAt;
            if (elapsed < ActAfterSeconds)
            {
                int left = (int)Math.Ceiling(ActAfterSeconds - elapsed);
                return Status(HoldStage.Waiting, "Opponent disconnected",
                    "Waiting for them to come back… " + left, null);
            }
            int end = Math.Max(0, (int)Math.Ceiling(EndAfterSeconds - elapsed));
            string line = note != null && now < noteUntil
                ? note
                : (IsRanked ? "Claim the win, or keep waiting. The match ends in " : "Leave, or keep waiting. The match ends in ") + end + ".";
            return Status(HoldStage.CanAct, "Opponent disconnected", line, IsRanked ? "Claim win" : "Leave match");
        }

        private static HoldStatus Status(HoldStage stage, string title, string line, string action) =>
            new HoldStatus { Stage = stage, Title = title, Line = line, Action = action };

        private void Publish(HoldStatus status)
        {
            // The countdown line changes once a second; publishing the same text
            // every frame would rebuild the overlay for nothing.
            if (Current.Stage == status.Stage && Current.Ending == status.Ending && Current.Title == status.Title &&
                Current.Line == status.Line && Current.Action == status.Action && Current.Result == status.Result)
                return;
            Current = status;
            Changed?.Invoke(status);
        }
    }
}
