using NodeWar.Simulation;

namespace NodeWar.UI
{
    public static class ResourceProduction
    {
        public const int MaxInFlight = 30;

        // Writes every in-flight job's progress into <paramref name="into"/>,
        // nearest to landing first, and returns how many were written. Never
        // writes more than the array holds.
        public static int InFlight(SimulationState state, GameBalanceData balance, int playerID,
            ResourceKind resource, float tickAlpha, float[] into)
        {
            if (state == null || into == null || into.Length == 0) return 0;
            if (state.villagers == null || state.nodes == null || state.players == null) return 0;

            int count = 0;

            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData villager = state.villagers[i];

                if (villager.ownerID != playerID) continue;
                if (villager.state != VillagerState.Working) continue;
                if (villager.isConsumed) continue;
                if (villager.productionTicksMax <= 0) continue;
                if (villager.currentNodeID < 0 || villager.currentNodeID >= state.nodes.Length) continue;

                if (!TryYield(state, balance, villager, state.nodes[villager.currentNodeID], out ResourceKind kind))
                    continue;

                if (kind != resource) continue;

                Insert(into, ref count, Progress(villager, tickAlpha));
            }

            return count;
        }

        // How far through its cycle one job is, 0 to 1, smoothed across the
        // tick by <paramref name="tickAlpha"/> so the fill moves at render
        // rate rather than stepping ten times a second. Same reading
        // ProductionContent and ForgeContent take of the same two fields.
        public static float Progress(VillagerData villager, float tickAlpha)
        {
            if (villager.productionTicksMax <= 0) return 0f;

            float done = 1f - (villager.productionTicksRemaining - tickAlpha) / villager.productionTicksMax;

            if (done < 0f) return 0f;
            if (done > 1f) return 1f;
            return done;
        }

        // What this villager's district will yield, and whether it will yield
        // anything at all. See TickProduction - this mirrors it, and the one
        // case where a running timer produces nothing is the forge that
        // cannot pay its material.
        public static bool TryYield(SimulationState state, GameBalanceData balance,
            VillagerData villager, NodeData node, out ResourceKind kind)
        {
            switch (node.districtType)
            {
                case DistrictType.Farm:
                    kind = ResourceKind.Food;
                    return true;

                case DistrictType.Mine:
                    kind = ResourceKind.Materials;
                    return true;

                case DistrictType.Forge:
                    kind = ResourceKind.Metal;
                    if (node.materialAllocation <= 0) return false;
                    if (villager.ownerID < 0 || villager.ownerID >= state.players.Length) return false;
                    return state.players[villager.ownerID].materials >= 1;

                default:
                    kind = ResourceKind.Food;
                    return false;
            }
        }

        // Insertion sort, descending, into a fixed array. A player has at most
        // a couple of dozen villagers and this runs once per resource per
        // frame, so the simple shape beats the clever one. Strictly-greater
        // keeps equal jobs in villager order rather than shuffling them.
        private static void Insert(float[] into, ref int count, float progress)
        {
            int at = count;
            while (at > 0 && progress > into[at - 1]) at--;

            if (at >= into.Length) return;

            int last = count < into.Length ? count : into.Length - 1;
            for (int i = last; i > at; i--) into[i] = into[i - 1];

            into[at] = progress;
            if (count < into.Length) count++;
        }
    }
}
