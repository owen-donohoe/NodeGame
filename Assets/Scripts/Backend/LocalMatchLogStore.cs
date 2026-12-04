using System;
using System.IO;
using UnityEngine;

namespace NodeWar.Backend
{
    public static class LocalMatchLogStore
    {
        public const string Extension = ".nwml";
        public const int KeepNewest = 20;

        public static string Folder => Path.Combine(Application.persistentDataPath, "MatchLogs");

        /// <summary>Returns the saved path, or null on I/O failure so a lost replay cannot end the match.</summary>
        public static string Save(string matchId, byte[] bytes)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, matchId + Extension);
                File.WriteAllBytes(path, bytes);
                Prune();
                Debug.Log("[MatchLog] Saved " + bytes.Length + " bytes to " + path);
                return path;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[MatchLog] Could not save match " + matchId + ": " + e.Message);
                return null;
            }
        }

        private static void Prune()
        {
            FileInfo[] files = new DirectoryInfo(Folder).GetFiles("*" + Extension);
            if (files.Length <= KeepNewest) return;

            // Newest first; the name breaks ties so the order never depends on
            // what the file system happens to return.
            Array.Sort(files, (a, b) =>
            {
                int byTime = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                return byTime != 0 ? byTime : string.CompareOrdinal(a.Name, b.Name);
            });
            for (int i = KeepNewest; i < files.Length; i++)
                files[i].Delete();
        }
    }
}
