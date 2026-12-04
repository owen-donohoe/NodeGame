using System;
using System.Linq;
using System.Threading.Tasks;
using NodeWar.Backend;
using NodeWar.MatchLog;
using NodeWar.Progression;

namespace NodeWar.Cloud
{
    public sealed class MatchReporting
    {
        private const int RetryLimit = 3;
        private readonly IMatchRecordStore matches;
        private readonly Func<string, ISettlementPlayerStore> players;
        private readonly Referee referee;
        private readonly MatchSettler settler;
        private readonly MatchDiscipline discipline;

        public MatchReporting(IMatchRecordStore matches, Func<string, ISettlementPlayerStore> players,
            Referee referee, InventoryRules inventory, MatchDiscipline discipline = null)
        {
            this.matches = matches ?? throw new ArgumentNullException(nameof(matches));
            this.players = players ?? throw new ArgumentNullException(nameof(players));
            this.referee = referee ?? throw new ArgumentNullException(nameof(referee));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            this.settler = new MatchSettler(players, inventory);
            this.discipline = discipline;
        }

        // Refusals are an audit trail, not decision state.
        private const int MaxRefusalsPerPlayer = 3;

        public async Task<MatchReportingResult> Report(string matchId, string callerId, byte[] logBytes, long now)
        {
            if (string.IsNullOrWhiteSpace(matchId) || string.IsNullOrWhiteSpace(callerId))
                return new MatchReportingResult { message = "Match and authenticated caller are required." };
            int conflicts = 0;
            bool haveOwnReport = false;
            while (true)
            {
                var read = await matches.ReadAsync(matchId);
                var record = read.Record;
                if (record == null) return new MatchReportingResult { message = "Match not found." };
                int caller = Array.IndexOf(record.playerIds, callerId);
                if (caller < 0) return new MatchReportingResult { message = "Caller is not in this match." };

                if (record.state == MatchRecordState.Settled || record.state == MatchRecordState.Void ||
                    record.state == MatchRecordState.Disputed)
                {
                    if (discipline == null || await discipline.Apply(record, now))
                        foreach (string id in record.playerIds)
                            await ActiveMatchClaims.Release(players(id), matchId);
                }

                if (record.reports.Any(r => r.pendingLogBase64 != null))
                {
                    // Only the CAS-winning report owns log-N. Retaining the bytes
                    // until this copy completes also recovers a crash before SaveLog.
                    foreach (var report in record.reports)
                        if (report.pendingLogBase64 != null)
                        {
                            await matches.SaveLog(matchId, report.playerIndex, report.pendingLogBase64);
                            report.pendingLogBase64 = null;
                        }
                }
                else if (record.state == MatchRecordState.Settled || record.state == MatchRecordState.Void ||
                    record.state == MatchRecordState.Disputed)
                {
                    return new MatchReportingResult
                    {
                        state = record.state, message = record.state.ToString(),
                        playerState = record.state == MatchRecordState.Settled
                            ? (await players(callerId).ReadForSettlementAsync()).State : null
                    };
                }
                else if (record.forfeitedBy == 0 || record.forfeitedBy == 1 || MatchSettler.Agreed(record))
                {
                    // Agreement or a forfeit, and its server timestamp, were
                    // committed before either player write. Finish that decision
                    // even after claims expire. A forfeit outranks the logs.
                    int winner = record.forfeitedBy == 0 || record.forfeitedBy == 1
                        ? 1 - record.forfeitedBy
                        : record.reports.First(r => r.accepted).winner;
                    record.state = await settler.Settle(record, winner, now)
                        ? MatchRecordState.Settled : MatchRecordState.Void;
                    if (record.state == MatchRecordState.Void) record.outcomes = null;
                }
                else if (now >= record.createdUnixSeconds + ActiveMatchClaims.LifetimeSeconds ||
                    !await ActiveMatchClaims.HoldsClaims(players, record, now))
                {
                    record.state = MatchRecordState.Void;
                }
                else if (record.state == MatchRecordState.Pending && now > record.pendingUnixSeconds &&
                    now - record.pendingUnixSeconds > ActiveMatchClaims.PendingTimeoutSeconds)
                {
                    record.state = MatchRecordState.Void;
                    record.pendingTimeoutVoid = true;
                }
                else
                {
                    if (haveOwnReport)
                    {
                        // Our report was committed on an earlier pass; don't verify
                        // the same bytes twice.
                        var mine = record.reports.LastOrDefault(r => r.playerIndex == caller);
                        return new MatchReportingResult { state = record.state,
                            message = mine != null && mine.accepted ? "Awaiting opponent report." : mine?.error };
                    }

                    // A refused report never consumes the player's slot: a later valid
                    // upload can still settle the match.
                    var acceptedPrevious = record.reports.FirstOrDefault(r => r.playerIndex == caller && r.accepted);
                    if (acceptedPrevious != null)
                        return new MatchReportingResult { state = record.state, message = "Awaiting opponent report." };

                    var report = Verify(record, caller, logBytes);
                    record.reports.Add(report);
                    haveOwnReport = true;
                    if (!report.accepted)
                    {
                        TrimRefusals(record, caller);
                        if (report.unfinished) DecideIfBothLeft(record, now);
                    }
                    else
                    {
                        if (record.state == MatchRecordState.Open)
                        {
                            record.state = MatchRecordState.Pending;
                            record.pendingUnixSeconds = now;
                        }
                        if (record.reports.Count(r => r.accepted) == 2)
                        {
                            if (MatchSettler.Agreed(record)) record.settlementUnixSeconds = now;
                            else record.state = MatchRecordState.Disputed;
                        }
                    }
                }

                try { await matches.WriteAsync(record, read.WriteLock); }
                catch (RecordConflictException)
                {
                    if (++conflicts >= RetryLimit) throw;
                    // Discard this decision and all its mutable objects. Re-read
                    // membership, reports, timeout and terminal state on every retry.
                    haveOwnReport = false;
                }
            }
        }

        private MatchReport Verify(MatchRecord record, int caller, byte[] bytes)
        {
            var report = new MatchReport { playerIndex = caller };
            if (bytes != null && bytes.Length > Referee.MaxLogBytes)
            { report.error = "log exceeds 512 KB"; return report; }
            if (bytes != null) report.pendingLogBase64 = Convert.ToBase64String(bytes);
            if (!MatchLogFormat.TryRead(bytes, out var log, out string error))
            { report.error = error; return report; }
            error = MatchEligibility.Check(record, log);
            if (error != null) { report.error = error; return report; }

            var verdict = referee.Verify(bytes);
            report.winner = verdict.winner;
            report.endTick = verdict.endTick;
            report.finalHash = verdict.finalHash;
            report.accepted = verdict.ok && verdict.gameOver && (verdict.winner == 0 || verdict.winner == 1);
            report.error = report.accepted ? null : verdict.error ?? "Replay did not end in a rated win.";
            // Consistent, but stopped before the end: the player left. Kept with
            // its Core breaches in case the opponent left too.
            report.unfinished = verdict.ok && !verdict.gameOver && verdict.breaches != null &&
                                verdict.breaches.Length == 2;
            if (report.unfinished) report.breaches = verdict.breaches;
            if (report.accepted || report.unfinished)
                report.loadouts = log.loadouts.Select(l => new LastLoadout
                {
                    SuitIds = l.suits.Select(CatalogKeys.SuitLobbyId).Where(id => id != null).ToArray(),
                    DistrictIds = l.districts.Select(CatalogKeys.DistrictLobbyId).Where(id => id != null).ToArray()
                }).ToArray();
            return report;
        }

        // Both left: breaches at the earlier end tick decide (the last point two honest
        // logs still agree on; breaches only rise). Fewer wins, a tie voids, nobody is
        // struck. Logs are unsigned, so this trusts the shorter one.
        private static void DecideIfBothLeft(MatchRecord record, long now)
        {
            if (record.forfeitedBy == 0 || record.forfeitedBy == 1) return;
            if (record.reports.Any(r => r.accepted)) return;

            MatchReport first = LatestUnfinished(record, 0);
            MatchReport second = LatestUnfinished(record, 1);
            if (first == null || second == null) return;

            MatchReport earlier = first.endTick <= second.endTick ? first : second;
            int p0 = earlier.breaches[0];
            int p1 = earlier.breaches[1];
            if (p0 == p1)
            {
                record.state = MatchRecordState.Void;
                record.outcomes = null;
                return;
            }
            record.forfeitedBy = p0 > p1 ? 0 : 1;
            record.bothLeft = true;
            record.settlementUnixSeconds = now;
        }

        private static MatchReport LatestUnfinished(MatchRecord record, int player) =>
            record.reports.LastOrDefault(r => r.playerIndex == player && r.unfinished && r.breaches != null &&
                                              r.breaches.Length == 2);

        private static void TrimRefusals(MatchRecord record, int caller)
        {
            var refusals = record.reports.Where(r => r.playerIndex == caller && !r.accepted).ToList();
            while (refusals.Count > MaxRefusalsPerPlayer)
            {
                record.reports.Remove(refusals[0]);
                refusals.RemoveAt(0);
            }
        }
    }
}
