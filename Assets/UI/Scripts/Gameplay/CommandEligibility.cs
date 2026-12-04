using NodeWar.Simulation;

namespace NodeWar.UI
{
    public enum EquipRefusal
    {
        None,
        NoSuchVillager,
        NotYours,
        Dead,
        Consumed,
        Busy,
        AlreadySuited,
        NotCombatSuit,
        NodeNotYours,
        DoesNotFit,
        NotDrafted,
        CannotAfford
    }
    public enum RespawnRefusal
    {
        None,
        NoSuchVillager,
        NotYours,
        NotDead,
        Consumed,
        CannotAfford
    }
    public enum AllocationRefusal
    {
        None,
        NoSuchNode,
        NotYours,
        NotForge,
        Negative
    }

    public static class CommandEligibility
    {
        public static EquipRefusal Equip(SimulationState state, GameBalanceData balance,
                                         int playerID, int villagerID, SuitType suit)
        {
            EquipRefusal villager = EquipVillager(state, playerID, villagerID);
            if (villager != EquipRefusal.None) return villager;

            if (!GameBalanceData.IsCombatSuit(suit)) return EquipRefusal.NotCombatSuit;

            int nodeID = state.villagers[villagerID].currentNodeID;
            if (nodeID < 0 || nodeID >= state.nodes.Length) return EquipRefusal.NodeNotYours;
            if (state.nodes[nodeID].ownerID != playerID) return EquipRefusal.NodeNotYours;
            if (!balance.CanEquipSuitAtNode(suit, state.nodes[nodeID].districtType)) return EquipRefusal.DoesNotFit;

            return EquipSuit(state, balance, playerID, suit);
        }
        public static EquipRefusal EquipVillager(SimulationState state, int playerID, int villagerID)
        {
            if (villagerID < 0 || villagerID >= state.villagers.Length) return EquipRefusal.NoSuchVillager;

            VillagerData v = state.villagers[villagerID];
            if (v.ownerID != playerID) return EquipRefusal.NotYours;
            if (v.state == VillagerState.Dead) return EquipRefusal.Dead;
            if (v.isConsumed) return EquipRefusal.Consumed;
            if (v.state != VillagerState.Idle) return EquipRefusal.Busy;
            if (GameBalanceData.IsCombatSuit(v.suit) || v.suit == SuitType.Minion) return EquipRefusal.AlreadySuited;

            return EquipRefusal.None;
        }
        public static EquipRefusal EquipSuit(SimulationState state, GameBalanceData balance,
                                             int playerID, SuitType suit)
        {
            if (!HasDrafted(state, playerID, suit)) return EquipRefusal.NotDrafted;

            SuitStats stats = balance.GetSuitStats(suit, state.players[playerID].SuitEra(suit));
            if (state.players[playerID].food < stats.foodCost) return EquipRefusal.CannotAfford;
            if (state.players[playerID].materials < stats.materialCost) return EquipRefusal.CannotAfford;

            return EquipRefusal.None;
        }

        public static bool HasDrafted(SimulationState state, int playerID, SuitType suit)
        {
            int[] drafted = state.players[playerID].draftedSuits;
            if (drafted == null) return false;

            for (int i = 0; i < drafted.Length; i++)
            {
                if (drafted[i] == (int)suit) return true;
            }

            return false;
        }
        public static int RespawnCost(SimulationState state, GameBalanceData balance, int playerID)
        {
            int reductionPercent = InfirmaryReductionPercent(state, balance, playerID);
            return balance.PaidRespawnCost(state.players[playerID].paidRespawns, reductionPercent);
        }

        public static RespawnRefusal Respawn(SimulationState state, GameBalanceData balance,
                                             int playerID, int villagerID)
        {
            if (villagerID < 0 || villagerID >= state.villagers.Length) return RespawnRefusal.NoSuchVillager;

            VillagerData v = state.villagers[villagerID];
            if (v.ownerID != playerID) return RespawnRefusal.NotYours;
            if (v.state != VillagerState.Dead) return RespawnRefusal.NotDead;
            if (v.isConsumed) return RespawnRefusal.Consumed;
            if (state.players[playerID].food < RespawnCost(state, balance, playerID)) return RespawnRefusal.CannotAfford;

            return RespawnRefusal.None;
        }
        public static int RespawnTarget(SimulationState state, int playerID)
        {
            int best = -1;

            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (v.state != VillagerState.Dead) continue;
                if (v.isConsumed) continue;

                if (best < 0 || v.respawnTicksRemaining > state.villagers[best].respawnTicksRemaining)
                    best = i;
            }

            return best;
        }

        private static int InfirmaryReductionPercent(SimulationState state, GameBalanceData balance, int playerID)
        {
            int percent = 0;

            for (int node = 0; node < state.nodes.Length; node++)
                percent += GameSimulation.CountInfirmaryWorkers(state, node, playerID) *
                    balance.GetDistrictStats(DistrictType.Infirmary, state.nodes[node].districtEra).respawnCostReductionPercent;
            return percent;
        }

        // The ProcessSetAllocation check. Floor 0 and no ceiling: the simulation
        // accepts any non-negative allocation, so the UI must not invent a
        // maximum.
        public static AllocationRefusal Allocation(SimulationState state, int playerID, int nodeID, int value)
        {
            if (nodeID < 0 || nodeID >= state.nodes.Length) return AllocationRefusal.NoSuchNode;
            if (state.nodes[nodeID].ownerID != playerID) return AllocationRefusal.NotYours;
            if (state.nodes[nodeID].districtType != DistrictType.Forge) return AllocationRefusal.NotForge;
            if (value < 0) return AllocationRefusal.Negative;

            return AllocationRefusal.None;
        }
    }
}
