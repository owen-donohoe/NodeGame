using System;
using System.Threading.Tasks;

namespace NodeWar.Backend
{
    /// <summary>Uses caller time to enforce server-exchange deadlines and raises one terminal event.</summary>
    public sealed class RankedRendezvous
    {
        private const double PollIntervalSeconds = 2.0;

        private const double HostConnectDeadlineSeconds = 22.0;

        private const double CodeWaitDeadlineSeconds = 15.0;

        private const double PostJoinDeadlineSeconds = 15.0 + 12.0;

        private readonly IRankedMatchService service;
        private readonly IRankedConnection connection;
        private readonly string matchId;
        private readonly RendezvousResult roster;
        private readonly bool isHost;

        private bool active;
        private bool finished;
        private bool callInFlight;

        private double startedAtSeconds;

        private bool publishConfirmed;
        private double publishSucceededAtSeconds = -1;
        private double lastPublishAttemptAtSeconds = -1;

        private string discoveredCode;
        private bool joinCalled;
        private double joinedAtSeconds = -1;
        private double lastPollAtSeconds;

        /// <summary>Raised exactly once, when the connection is up. ConfirmConnectedAsync has already been fired.</summary>
        public event Action Connected;

        /// <summary>Raised exactly once, with a short reason, when the attempt cannot continue.</summary>
        public event Action<string> Failed;

        public RankedRendezvous(IRankedMatchService service, IRankedConnection connection, string matchId, RendezvousResult roster)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
            this.connection = connection ?? throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrWhiteSpace(matchId))
                throw new ArgumentException("matchId must not be blank.", nameof(matchId));
            this.matchId = matchId;
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            isHost = roster.slot == 0;
        }

        /// <summary>True while an attempt is in progress and Tick should be called.</summary>
        public bool IsActive => active;

        public void Start(double now)
        {
            if (finished) return;

            if (IsTerminalOrMissing(roster))
            {
                Fail(FailureReason(roster));
                return;
            }
            if (roster.playerIds == null || roster.slot < 0)
            {
                Fail("Rendezvous roster missing player data.");
                return;
            }

            startedAtSeconds = now;
            lastPollAtSeconds = now;
            active = true;

            if (isHost)
                connection.Host(matchId, roster.playerIds);
            // The guest waits for Tick to begin polling for the join code.
        }

        /// <summary>Call every frame the rendezvous is in progress. No-ops once inactive.</summary>
        public void Tick(double now)
        {
            if (!active || finished) return;

            if (connection.Phase == RankedConnectionPhase.Failed)
            {
                Fail(Truncate(connection.FailureMessage));
                return;
            }

            if (isHost) TickHost(now);
            else TickGuest(now);
        }

        /// <summary>Cancels the connection and leaves the match without raising Failed.</summary>
        public void Cancel()
        {
            if (finished) return;
            finished = true;
            active = false;
            connection.Cancel();
            _ = LeaveSwallowedAsync();
        }

        private void TickHost(double now)
        {
            if (connection.Phase == RankedConnectionPhase.Connected)
            {
                Succeed();
                return;
            }

            if (publishConfirmed)
            {
                if (publishSucceededAtSeconds < 0) publishSucceededAtSeconds = now;
                if (now - publishSucceededAtSeconds > HostConnectDeadlineSeconds)
                    Fail("Timed out waiting for the opponent to connect.");
                return;
            }

            string code = connection.JoinCode;
            if (code == null) return;

            if (callInFlight) return;
            if (lastPublishAttemptAtSeconds >= 0 && now - lastPublishAttemptAtSeconds < PollIntervalSeconds) return;

            lastPublishAttemptAtSeconds = now;
            callInFlight = true;
            _ = PublishAsync(code);
        }

        private async Task PublishAsync(string code)
        {
            try
            {
                RendezvousResult result = await service.RendezvousAsync(matchId, code);
                if (finished) return;
                if (IsTerminalOrMissing(result))
                {
                    Fail(FailureReason(result));
                    return;
                }
                publishConfirmed = true;
            }
            catch
            {
                // Retried on the next 2s poll by TickHost's cadence gate.
            }
            finally
            {
                callInFlight = false;
            }
        }

        private void TickGuest(double now)
        {
            if (joinCalled)
            {
                if (connection.Phase == RankedConnectionPhase.Connected)
                {
                    Succeed();
                    return;
                }
                if (now - joinedAtSeconds > PostJoinDeadlineSeconds)
                    Fail("Timed out waiting for the connection after joining.");
                return;
            }

            if (discoveredCode != null)
            {
                connection.Join(matchId, roster.playerIds, discoveredCode);
                joinCalled = true;
                joinedAtSeconds = now;
                return;
            }

            if (now - startedAtSeconds > CodeWaitDeadlineSeconds)
            {
                Fail("Timed out waiting for the host's join code.");
                return;
            }

            if (callInFlight) return;
            if (now - lastPollAtSeconds < PollIntervalSeconds) return;

            lastPollAtSeconds = now;
            callInFlight = true;
            _ = PollForCodeAsync();
        }

        private async Task PollForCodeAsync()
        {
            try
            {
                RendezvousResult result = await service.RendezvousAsync(matchId, null);
                if (finished) return;
                if (IsTerminalOrMissing(result))
                {
                    Fail(FailureReason(result));
                    return;
                }
                if (result.joinCode != null) discoveredCode = result.joinCode;
            }
            catch
            {
                // Retried on the next 2s poll by TickGuest's cadence gate.
            }
            finally
            {
                callInFlight = false;
            }
        }

        private void Succeed()
        {
            if (finished) return;
            finished = true;
            active = false;
            _ = ConfirmConnectedSwallowedAsync();
            Connected?.Invoke();
        }

        private void Fail(string reason)
        {
            if (finished) return;
            finished = true;
            active = false;
            connection.Cancel();
            _ = LeaveSwallowedAsync();
            Failed?.Invoke(reason);
        }

        private async Task ConfirmConnectedSwallowedAsync()
        {
            try { await service.ConfirmConnectedAsync(matchId); }
            catch { /* recording only; never surfaces into Tick. */ }
        }

        private async Task LeaveSwallowedAsync()
        {
            try { await service.LeaveAsync(matchId, false); }
            catch { /* best-effort cleanup; never surfaces into Tick. */ }
        }

        private static bool IsTerminalOrMissing(RendezvousResult result)
        {
            if (result == null || result.state == null) return true;
            switch (result.state.Value)
            {
                case MatchRecordState.Settled:
                case MatchRecordState.Void:
                case MatchRecordState.Disputed:
                    return true;
                default:
                    return false;
            }
        }

        private static string FailureReason(RendezvousResult result)
        {
            if (!string.IsNullOrWhiteSpace(result?.message)) return Truncate(result.message);
            if (result?.state == null) return "Match record is no longer available.";
            return "Match record is " + result.state.Value + ".";
        }

        private static string Truncate(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return "Rendezvous failed.";
            return message.Length > 140 ? message.Substring(0, 140) : message;
        }
    }
}
