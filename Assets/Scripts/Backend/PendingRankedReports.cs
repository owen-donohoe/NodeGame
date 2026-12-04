using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace NodeWar.Backend
{
    /// <summary>Player-scoped uploads survive retries and replay-log pruning until any server answer.</summary>
    public static class PendingRankedReports
    {
        private const string Separator = "__";

        public static string Folder => Path.Combine(Application.persistentDataPath, "PendingReports");

        private static Task running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            running = null;
        }

        public static void Add(string playerId, string matchId, byte[] log)
        {
            if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(matchId) || log == null) return;
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(PathFor(playerId, matchId), log);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[RankedReports] Could not keep match " + matchId + " for retry: " + e.Message);
            }
        }

        /// <summary>Shares one upload pass for the signed-in player and absorbs failures for later retry.</summary>
        public static Task RetryAsync()
        {
            if (running == null || running.IsCompleted) running = RetryAllAsync();
            return running;
        }

        private static async Task RetryAllAsync()
        {
            string playerId;
            string[] files;
            try
            {
                playerId = BackendServices.Account.Current?.PlayerId;
                if (string.IsNullOrEmpty(playerId) || !Directory.Exists(Folder)) return;
                files = Directory.GetFiles(Folder, playerId + Separator + "*" + LocalMatchLogStore.Extension);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RankedReports] Could not list pending reports: " + e.Message);
                return;
            }

            // Ordinal order, so retries never depend on what the file system returns.
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string path in files)
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string matchId = name.Substring(playerId.Length + Separator.Length);
                try
                {
                    byte[] log = File.ReadAllBytes(path);
                    MatchReportingResult result = await BackendServices.MatchReports.ReportAsync(matchId, log);
                    Debug.Log("[RankedReports] " + matchId + ": " +
                              (result?.state?.ToString() ?? "refused") + " " + (result?.message ?? ""));
                    File.Delete(path);
                }
                catch (Exception e)
                {
                    // Offline, a timeout, a server error: keep it for the next pass.
                    Debug.LogWarning("[RankedReports] Upload for " + matchId + " failed, will retry: " + e.Message);
                }
            }
        }

        private static string PathFor(string playerId, string matchId)
        {
            return Path.Combine(Folder, playerId + Separator + matchId + LocalMatchLogStore.Extension);
        }
    }
}
