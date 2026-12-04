using UnityEngine;
using NodeWar.Config;
using NodeWar.Simulation;
using NodeWar.Contracts;

namespace NodeWar.Network
{
    public static class LocalBuildIdentity
    {
        private static bool resolved;
        private static BuildIdentity current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            resolved = false;
        }

        public static BuildIdentity Current
        {
            get
            {
                if (!resolved)
                {
                    current = new BuildIdentity(
                        InputSerializer.ProtocolVersion,
                        (ushort)SimulationVersion.Current,
                        ContentHashOf(GameBalance.LoadShared()));
                    resolved = true;
                }
                return current;
            }
        }

        /// <summary>
        /// This build's claim about a shipped map: its ID, the fingerprint of the catalog's
        /// board, and the simulation version and balance it will play it with. Throws for a
        /// map the catalog does not have.
        /// </summary>
        public static MatchSetup SetupFor(string mapId)
        {
            return MatchSetup.ForShippedMap(mapId, Current.content);
        }

        internal static int ContentHashOf(GameBalance balance)
        {
            if (balance == null)
            {
                throw new System.InvalidOperationException("Shared GameBalance not found under Resources/"
                    + GameBalance.SharedResourceName + ".");
            }
            return BalanceHasher.Hash(balance.Data);
        }
    }
}
