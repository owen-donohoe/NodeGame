using NodeWar.Simulation;
using System.Collections.Generic;

namespace NodeWar.Input
{
    /// <summary>Priority bot; command cooldowns prevent oscillation and earlier priorities reserve villagers.</summary>
    public class BotPlayer
    {
        private readonly SimulationState state;
        private readonly InputBuffer inputBuffer;
        private readonly int playerID;
        private readonly int enemyID;

        private int[] commandCooldownUntil;

        private bool[] claimedThisTick;
        private int[] pathCostFrom;   // path cost from node i to the current sort target
        private int[] pathCostStamp;  // target that cost was computed for (-1 = none)

        private readonly int defaultLinkWeight;
        private readonly GameBalanceData balance;
        private readonly List<int> candidateScratch = new List<int>();
        private readonly List<int> soldierScratch = new List<int>();
        private readonly List<int> nonSoldierScratch = new List<int>();
        private readonly System.Comparison<int> pathCostComparison;

        public BotPlayer(SimulationState state, InputBuffer buffer, int playerID, int defaultLinkWeight)
            : this(state, buffer, playerID, defaultLinkWeight, GameBalanceData.Default()) { }

        public BotPlayer(SimulationState state, InputBuffer buffer, int playerID, int defaultLinkWeight, GameBalanceData balance)
        {
            pathCostComparison = ComparePathCost;
            this.balance = balance;
            this.state = state;
            this.inputBuffer = buffer;
            this.playerID = playerID;
            this.enemyID = 1 - playerID;
            this.defaultLinkWeight = defaultLinkWeight;
        }

        public void Evaluate()
        {
            if (state.gameOver) return;

            if (claimedThisTick == null || claimedThisTick.Length < state.villagers.Length)
                claimedThisTick = new bool[state.villagers.Length];
            if (commandCooldownUntil == null || commandCooldownUntil.Length < state.villagers.Length)
            {
                int[] newCooldowns = new int[state.villagers.Length];
                if (commandCooldownUntil != null)
                {
                    for (int i = 0; i < commandCooldownUntil.Length; i++)
                        newCooldowns[i] = commandCooldownUntil[i];
                }
                commandCooldownUntil = newCooldowns;
            }

            for (int i = 0; i < claimedThisTick.Length; i++)
                claimedThisTick[i] = false;

            if (pathCostFrom == null || pathCostFrom.Length < state.nodes.Length)
            {
                pathCostFrom = new int[state.nodes.Length];
                pathCostStamp = new int[state.nodes.Length];
            }
            for (int i = 0; i < pathCostStamp.Length; i++)
                pathCostStamp[i] = -1;

            CoreEmergency();
            CoreIntercept();
            RespawnDead();
            NodeDefense();
            Expansion();
            Military();
            EconomyManagement();
        }


        private void CoreEmergency()
        {
            int myCoreNode = state.players[playerID].coreNodeID;

            int enemiesOnCore = 0;
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != enemyID) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                if (v.currentNodeID == myCoreNode)
                    enemiesOnCore++;
            }

            if (enemiesOnCore == 0) return;

            // Emergency: override cooldowns, but preserve attackers already breaching.
            List<int> candidates = GetAllLivingVillagers();

            for (int i = 0; i < candidates.Count; i++)
            {
                int vid = candidates[i];
                VillagerData v = state.villagers[vid];

                if (v.currentNodeID == myCoreNode && v.state != VillagerState.Moving) continue;
                if (v.targetNodeID == myCoreNode) continue;

                IssueMoveForce(vid, myCoreNode); // Force = ignores cooldown
            }
        }


        private void CoreIntercept()
        {
            int myCoreNode = state.players[playerID].coreNodeID;

            int incomingThreats = 0;
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != enemyID) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                if (v.currentNodeID == myCoreNode) continue; // handled by Emergency

                if (v.targetNodeID == myCoreNode)
                {
                    incomingThreats++;
                    continue;
                }

                int dist = PathLength(v.currentNodeID, myCoreNode);
                if (dist >= 0 && dist <= 3)
                    incomingThreats++;
            }

            if (incomingThreats == 0) return;

            int toSend = incomingThreats + 1;
            List<int> soldiers = GetAvailableSoldiers();
            List<int> others = GetAvailableNonSoldiers(false);

            SortByPathCostTo(soldiers, myCoreNode);
            SortByPathCostTo(others, myCoreNode);

            for (int i = 0; i < soldiers.Count && toSend > 0; i++)
            {
                int vid = soldiers[i];
                VillagerData v = state.villagers[vid];
                if (v.currentNodeID == myCoreNode && v.state != VillagerState.Moving) continue;
                if (v.targetNodeID == myCoreNode) continue;

                IssueMove(vid, myCoreNode);
                toSend--;
            }

            for (int i = 0; i < others.Count && toSend > 0; i++)
            {
                int vid = others[i];
                VillagerData v = state.villagers[vid];
                if (v.currentNodeID == myCoreNode && v.state != VillagerState.Moving) continue;
                if (v.targetNodeID == myCoreNode) continue;

                IssueMove(vid, myCoreNode);
                toSend--;
            }
        }


        private void RespawnDead()
        {
            int food = state.players[playerID].food;
            int plannedRespawns = 0;

            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (v.state != VillagerState.Dead) continue;
                if (v.isConsumed) continue;

                int cost = CommandProcessor.GetRespawnCost(state, playerID, plannedRespawns);
                if (food < cost) return;
                food -= cost;
                plannedRespawns++;

                GameCommand cmd = new GameCommand
                {
                    type = CommandType.Respawn,
                    playerID = playerID,
                    villagerID = i,
                    issuedOnTick = state.tickCount
                };
                inputBuffer.EnqueueCommand(cmd);
            }
        }


        private void NodeDefense()
        {
            for (int n = 0; n < state.nodes.Length; n++)
            {
                NodeData node = state.nodes[n];
                if (node.ownerID != playerID) continue;
                if (node.districtType == DistrictType.Core) continue; // handled above

                if (node.districtType != DistrictType.Farm &&
                    node.districtType != DistrictType.Mine &&
                    node.districtType != DistrictType.Barracks)
                    continue;

                int enemyCount = CountEnemiesOnNode(n);
                if (enemyCount == 0) continue;

                int toSend = enemyCount + 1;

                List<int> soldiers = GetAvailableSoldiers();
                SortByPathCostTo(soldiers, n);

                for (int i = 0; i < soldiers.Count && toSend > 0; i++)
                {
                    int vid = soldiers[i];
                    if (state.villagers[vid].currentNodeID == n) continue;
                    if (state.villagers[vid].targetNodeID == n) continue;
                    IssueMove(vid, n);
                    toSend--;
                }

                if (toSend > 0)
                {
                    List<int> others = GetAvailableNonSoldiers(false);
                    SortByPathCostTo(others, n);

                    for (int i = 0; i < others.Count && toSend > 0; i++)
                    {
                        int vid = others[i];
                        if (state.villagers[vid].currentNodeID == n) continue;
                        if (state.villagers[vid].targetNodeID == n) continue;
                        IssueMove(vid, n);
                        toSend--;
                    }
                }
            }
        }


        private void Expansion()
        {
            int maxClaimers = 4; // matches simulation MAX_CLAIMERS_PER_NODE


            int ownedVillages = CountOwnedOfType(DistrictType.Village);
            int ownedFarms = CountOwnedOfType(DistrictType.Farm);
            int ownedMines = CountOwnedOfType(DistrictType.Mine);
            int ownedBarracks = CountOwnedOfType(DistrictType.Barracks);

            if (ownedVillages < 1)
            {
                SendClaimersToClosestUnowned(DistrictType.Village, maxClaimers);
                return;
            }

            if (ownedFarms < 1)
            {
                SendClaimersToClosestUnowned(DistrictType.Farm, maxClaimers);
                return;
            }

            if (ownedMines < 1)
            {
                SendClaimersToClosestUnowned(DistrictType.Mine, maxClaimers);
                return;
            }

            if (ownedBarracks < 1)
            {
                SendClaimersToClosestUnowned(DistrictType.Barracks, maxClaimers);
                return;
            }

            if (ownedVillages < 2)
            {
                SendClaimersToClosestUnowned(DistrictType.Village, maxClaimers);
                return;
            }

            if (ownedFarms < 2)
            {
                SendClaimersToClosestUnowned(DistrictType.Farm, maxClaimers);
                return;
            }

            if (ownedMines < 2)
            {
                SendClaimersToClosestUnowned(DistrictType.Mine, maxClaimers);
                return;
            }
        }


        private void Military()
        {
            if (!OwnsNodeOfType(DistrictType.Barracks)) return;

            EquipAtBarracks();

            AttackWithWolfpack(3);
        }

        private void EquipAtBarracks()
        {
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (v.state != VillagerState.Idle) continue;
                if (GameBalanceData.IsCombatSuit(v.suit)) continue;
                if (v.isConsumed) continue;
                if (claimedThisTick[i]) continue;

                int nodeID = v.currentNodeID;
                if (state.nodes[nodeID].districtType != DistrictType.Barracks) continue;
                if (state.nodes[nodeID].ownerID != playerID) continue;

                SuitType choice = BotSuitChoice.Choose(state, balance, playerID, nodeID);
                if (choice == SuitType.None) continue;

                GameCommand cmd = new GameCommand
                {
                    type = CommandType.Equip,
                    playerID = playerID,
                    villagerID = i,
                    issuedOnTick = state.tickCount,
                    value = (int)choice
                };
                inputBuffer.EnqueueCommand(cmd);
                claimedThisTick[i] = true;
            }
        }

        private void AttackWithWolfpack(int packSize)
        {
            int enemyCore = state.players[enemyID].coreNodeID;

            List<int> readySoldiers = candidateScratch;
            readySoldiers.Clear();
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                // A breacher is already an attacker on target, even without a combat suit.
                if (v.state == VillagerState.Breaching && !v.isConsumed)
                {
                    readySoldiers.Add(i);
                    continue;
                }
                if (!GameBalanceData.IsCombatSuit(v.suit)) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                if (v.state == VillagerState.Fighting) continue;
                if (claimedThisTick[i]) continue;

                if (v.targetNodeID == enemyCore)
                {
                    readySoldiers.Add(i);
                    continue;
                }

                if (v.state == VillagerState.Idle || IsOffCooldown(i))
                    readySoldiers.Add(i);
            }

            if (readySoldiers.Count < packSize) return;

            for (int i = 0; i < readySoldiers.Count; i++)
            {
                int vid = readySoldiers[i];
                if (state.villagers[vid].targetNodeID == enemyCore) continue;
                if (state.villagers[vid].currentNodeID == enemyCore) continue;
                IssueMove(vid, enemyCore);
            }
        }


        private void EconomyManagement()
        {
            ManageProduction(DistrictType.Farm, state.players[playerID].food, true);
            ManageProduction(DistrictType.Mine, state.players[playerID].materials, false);
        }

        private void ManageProduction(DistrictType type, int currentResource, bool alwaysKeepOne)
        {
            for (int n = 0; n < state.nodes.Length; n++)
            {
                NodeData node = state.nodes[n];
                if (node.districtType != type) continue;
                if (node.ownerID != playerID) continue;

                int workers = CountFriendlyWorkersOnNode(n);

                int desiredWorkers;
                if (currentResource >= 20)
                    desiredWorkers = alwaysKeepOne ? 1 : 0;
                else if (currentResource >= 10)
                    desiredWorkers = 1;
                else
                    desiredWorkers = 2;

                if (alwaysKeepOne && desiredWorkers < 1)
                    desiredWorkers = 1;

                if (workers > desiredWorkers)
                {
                    int toRemove = workers - desiredWorkers;
                    for (int i = 0; i < state.villagers.Length && toRemove > 0; i++)
                    {
                        VillagerData v = state.villagers[i];
                        if (v.ownerID != playerID) continue;
                        if (v.currentNodeID != n) continue;
                        if (v.state != VillagerState.Working) continue;
                        if (v.isConsumed) continue;
                        if (claimedThisTick[i]) continue;

                        int destination = FindClosestOwnedNodeOfType(DistrictType.Barracks, n);
                        if (destination < 0)
                            destination = state.players[playerID].coreNodeID;

                        IssueMove(i, destination);
                        toRemove--;
                    }
                }
                else if (workers < desiredWorkers)
                {
                    int needed = desiredWorkers - workers;
                    int inbound = CountVillagersHeadingTo(n);
                    needed -= inbound;

                    for (int s = 0; s < needed; s++)
                    {
                        int villager = GetClosestFreeNonSoldierTo(n);
                        if (villager < 0) break;
                        IssueMove(villager, n);
                    }
                }
            }
        }


        private void IssueMove(int villagerID, int targetNode)
        {
            if (claimedThisTick[villagerID]) return;
            if (!IsOffCooldown(villagerID)) return;

            IssueMoveForce(villagerID, targetNode);
        }

        private void IssueMoveForce(int villagerID, int targetNode)
        {
            if (claimedThisTick[villagerID]) return;

            VillagerData v = state.villagers[villagerID];
            if (v.state == VillagerState.Breaching) return;
            if (v.currentNodeID == targetNode && v.state != VillagerState.Moving) return;
            if (v.targetNodeID == targetNode) return;

            GameCommand cmd = new GameCommand
            {
                type = CommandType.Move,
                playerID = playerID,
                villagerID = villagerID,
                targetNodeID = targetNode,
                issuedOnTick = state.tickCount
            };
            inputBuffer.EnqueueCommand(cmd);
            claimedThisTick[villagerID] = true;

            int cooldownTicks = defaultLinkWeight * v.moveSpeedTicks + 1;
            commandCooldownUntil[villagerID] = state.tickCount + cooldownTicks;
        }

        private bool IsOffCooldown(int villagerID)
        {
            if (villagerID >= commandCooldownUntil.Length) return true;
            return state.tickCount >= commandCooldownUntil[villagerID];
        }


        private void SendClaimersToClosestUnowned(DistrictType type, int maxToSend)
        {
            int coreNode = state.players[playerID].coreNodeID;
            int targetNode = FindClosestUnownedNodeOfType(type, coreNode);
            if (targetNode < 0) return;

            int alreadyHeading = CountVillagersHeadingTo(targetNode);
            int toSend = maxToSend - alreadyHeading;
            if (toSend <= 0) return;

            for (int s = 0; s < toSend; s++)
            {
                int villager = GetClosestFreeNonSoldierTo(targetNode);
                if (villager < 0) break;
                IssueMove(villager, targetNode);
            }
        }


        private List<int> GetAllLivingVillagers()
        {
            List<int> result = candidateScratch;
            result.Clear();
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                // CoreEmergency must not pull attackers off the enemy core.
                if (v.state == VillagerState.Breaching) continue;
                result.Add(i);
            }
            return result;
        }

        private List<int> GetAvailableSoldiers()
        {
            List<int> result = soldierScratch;
            result.Clear();
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (!GameBalanceData.IsCombatSuit(v.suit)) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                if (v.state == VillagerState.Fighting) continue;
                if (v.state == VillagerState.Breaching) continue;
                if (claimedThisTick[i]) continue;
                result.Add(i);
            }
            return result;
        }

        private List<int> GetAvailableNonSoldiers(bool includeWorking)
        {
            List<int> result = nonSoldierScratch;
            result.Clear();
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (GameBalanceData.IsCombatSuit(v.suit)) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                if (v.state == VillagerState.Fighting) continue;
                if (v.state == VillagerState.Breaching) continue;
                if (!includeWorking && v.state == VillagerState.Working) continue;
                if (claimedThisTick[i]) continue;
                if (!IsOffCooldown(i)) continue;
                result.Add(i);
            }
            return result;
        }

        private int GetClosestFreeNonSoldierTo(int targetNode)
        {
            int bestID = -1;
            int bestCost = int.MaxValue;

            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (GameBalanceData.IsCombatSuit(v.suit)) continue;
                if (v.state != VillagerState.Idle) continue;
                if (v.isConsumed) continue;
                if (claimedThisTick[i]) continue;
                if (!IsOffCooldown(i)) continue;

                int cost = PathCost(v.currentNodeID, targetNode);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestID = i;
                }
            }
            return bestID;
        }

        private bool OwnsNodeOfType(DistrictType type)
        {
            for (int i = 0; i < state.nodes.Length; i++)
            {
                if (state.nodes[i].districtType == type && state.nodes[i].ownerID == playerID)
                    return true;
            }
            return false;
        }

        private int CountOwnedOfType(DistrictType type)
        {
            int count = 0;
            for (int i = 0; i < state.nodes.Length; i++)
            {
                if (state.nodes[i].districtType == type && state.nodes[i].ownerID == playerID)
                    count++;
            }
            return count;
        }

        private int CountEnemiesOnNode(int nodeID)
        {
            int count = 0;
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID == playerID) continue;
                if (v.currentNodeID != nodeID) continue;
                if (v.state == VillagerState.Dead || v.isConsumed) continue;
                count++;
            }
            return count;
        }

        private int CountFriendlyWorkersOnNode(int nodeID)
        {
            int count = 0;
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.currentNodeID != nodeID) continue;
                if (v.ownerID != playerID) continue;
                if (v.state != VillagerState.Working) continue;
                if (v.isConsumed) continue;
                count++;
            }
            return count;
        }

        private int CountVillagersHeadingTo(int nodeID)
        {
            int count = 0;
            for (int i = 0; i < state.villagers.Length; i++)
            {
                VillagerData v = state.villagers[i];
                if (v.ownerID != playerID) continue;
                if (v.state != VillagerState.Moving) continue;
                if (v.isConsumed) continue;
                if (v.targetNodeID == nodeID) count++;
            }
            return count;
        }

        private int FindClosestUnownedNodeOfType(DistrictType type, int fromNode)
        {
            int bestNode = -1;
            int bestCost = int.MaxValue;

            for (int i = 0; i < state.nodes.Length; i++)
            {
                if (state.nodes[i].districtType != type) continue;
                if (state.nodes[i].ownerID == playerID) continue;

                int cost = PathCost(fromNode, i);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestNode = i;
                }
            }
            return bestNode;
        }

        private int FindClosestOwnedNodeOfType(DistrictType type, int fromNode)
        {
            int bestNode = -1;
            int bestCost = int.MaxValue;

            for (int i = 0; i < state.nodes.Length; i++)
            {
                if (state.nodes[i].districtType != type) continue;
                if (state.nodes[i].ownerID != playerID) continue;

                int cost = PathCost(fromNode, i);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestNode = i;
                }
            }
            return bestNode;
        }

        private int PathCost(int fromNode, int toNode)
        {
            if (fromNode == toNode) return 0;
            int[] path = Pathfinding.FindPath(state, playerID, fromNode, toNode, GameSimulation.BaseMoveSpeedTicks);
            if (path.Length < 2) return int.MaxValue;

            int cost = 0;
            for (int i = 0; i < path.Length - 1; i++)
                cost += GameSimulation.GetLinkWeight(state, path[i], path[i + 1]);
            return cost;
        }

        // Cache per-source costs for this tick; ID breaks equal-cost ties.
        private void SortByPathCostTo(List<int> villagerIDs, int targetNode)
        {
            for (int i = 0; i < villagerIDs.Count; i++)
            {
                int from = state.villagers[villagerIDs[i]].currentNodeID;
                if (pathCostStamp[from] == targetNode) continue;
                pathCostFrom[from] = PathCost(from, targetNode);
                pathCostStamp[from] = targetNode;
            }

            villagerIDs.Sort(pathCostComparison);
        }

        private int ComparePathCost(int a, int b)
        {
            int byCost = pathCostFrom[state.villagers[a].currentNodeID]
                .CompareTo(pathCostFrom[state.villagers[b].currentNodeID]);
            return byCost != 0 ? byCost : a.CompareTo(b);
        }

        private int PathLength(int fromNode, int toNode)
        {
            if (fromNode == toNode) return 0;
            int[] path = Pathfinding.FindPath(state, playerID, fromNode, toNode, GameSimulation.BaseMoveSpeedTicks);
            if (path.Length < 2) return -1;
            return path.Length - 1;
        }
    }
}
