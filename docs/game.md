---
summary: Node War's player-facing rules: territory, districts, resources, units, drafting, eras and victory.
sources:
  - Assets/Scripts/Game/Simulation/SimulationState.cs
  - Assets/Scripts/Game/Simulation/GameSimulation.cs
  - Assets/Scripts/Game/Simulation/GameBalanceData.cs
  - Assets/Scripts/Game/Simulation/BoardConfigData.cs
  - Assets/Scripts/Game/Simulation/BankRules.cs
  - Assets/Scripts/Game/Simulation/PierGate.cs
  - Assets/Scripts/Game/Simulation/Pathfinding.cs
  - Assets/Scripts/Game/Simulation/Commands.cs
  - Assets/Scripts/Game/Simulation/CommandProcessor.cs
  - Assets/Scripts/Game/Simulation/DraftState.cs
  - Assets/Scripts/Backend/Shared/LoadoutCapacityPolicy.cs
  - Assets/Scripts/Backend/Shared/SuitTree.cs
  - Assets/Scripts/Backend/Shared/ContentTable.cs
  - Assets/Scripts/Game/Simulation/MatchFactory.cs
  - Assets/Data/Game/Balance/Resources/DefaultGameBalance.asset
  - Assets/Scripts/Game/Simulation/DistrictHealth.cs
  - Assets/Scripts/Game/Simulation/NodeActionRules.cs
verified: 01aebc96
---

# Node War

Node War is a 1v1 real-time strategy game on a graph of nodes. Players start at opposing Cores, claim territory, employ workers, equip fighters and trade attackers for breaches of the enemy Core. The board is moving from one node per cell to a tile grid with multi-tile districts (waves in [restructure.md](restructure.md)).

The game runs at 10 ticks per second. Numbers are shipped balance where stated, otherwise code defaults; balance and map are match content and can tune them.

## Board and opening

A map has Land, Lake, DeepLake and Ocean cells. Ocean is the edge and DeepLake inland water; neither ever carries a node. The board starts as water around authored land: Cores, islands and fixed districts. Drafting an ordinary district onto a Lake slot turns the cell to Land; a Pier keeps it Lake and carries a node. A shoal path derived from the starting land links every land piece, shows from the first draft turn and rises into Land when the draft ends. Then more Lake cells rise along thin paths so every node, including Piers, reaches the Core. Orthogonally adjacent node cells connect; open water is impassable.

The shipped `hourglass-01` map is a mirrored 7×7 grid ringed by ocean. Cores sit on the second row from each player's edge with an island between them, flanked by DeepLake, and the shoal path runs down the middle. Every other playable cell is a Lake slot, so each side's land is built during the draft and Piers can make side crossings. A land route always exists; a Pier is never the only crossing.

Each player begins with one owned Core and three villagers; other districts start neutral. A player may have at most 25 units. Dead bodies still count; permanently consumed units do not.

## Draft and loadouts

Both players agree to the same map and rules, then place districts in turns, P0 first. A loadout has five district and three suit slots. Era index equals arena index: era 0 fixes Farm, Mine, Town and Warrior; era 1 fixes Farm and Mine; era 2 onward fixes nothing. Fresh presets start with Farm, Mine, Town and Warrior. Clear keeps only the era's fixed items. Entering a queue requires each side full, or no further owned usable item to choose. Players draft only from their loadout.

Ordinary districts need an empty Land or Lake slot; a Pier needs an empty Lake slot off the shoal path; Cores, Ocean and DeepLake refuse picks. Unplaceable pieces are skipped, and drafting ends when neither player has a playable one. On timeout a still-legal parked piece is confirmed, otherwise the lowest playable pick gets a legal cell. Drafted districts keep their type and their placer's era when captured. A board can also offer upgrade slots that take the claimer's drafted district on full capture.

## Villagers and orders

A body is Idle, Moving, Working, Claiming, Fighting, Dead or Breaching. Default HP is 5, attack damage 1, attack cooldown 20 ticks. Production suits assign automatically at owned workplaces and drop on departure; combat suits are equipped deliberately and last until death.

Default link weight is 4 and body movement duration 4, giving 16 ticks per link. Entering your own Pier halves travel time, rounding up. A crossing's duration is fixed at departure.

Routes prefer friendly territory by relative cost: owned 50, friendly partial claim 75, neutral 100, enemy partial claim 150, enemy-owned 200. An own Pier is faster but counts as 100; enemy Piers add the expected time to neutralise them. A route may start or end at an enemy Core but never pass through it.

Any arrival can interrupt movement for combat or a breach. Retargeting mid-crossing never teleports: continuing through the approached node keeps progress, turning back costs the distance covered, and ordering the previous node cancels. Orders persist through fights and gates; an order during combat changes only the destination, and impossible routes change nothing. Survivors resume after combat, and resumed work or claiming starts next tick. A body ordered elsewhere does not work or claim at a node where it merely waits.

An enemy Pier is a gate. A body on it may retreat only to its previous node; any other departure waits while the Pier is claimed down to neutral, or waits idle if all claimer places are taken. Enemy pressure on a Pier stops at neutral before transit continues.

## Territory and district health

Each non-Core node has one tug-of-war claim bar. The shipped threshold is 5000 (default 10000). Up to four claimers per side push at 17 per body per tick. Pushing against an opponent's lean is multiplied by 4. A bar passes through neutral before the other side can own it. When both sides have claimers present, the bar freezes while combat resolves.

Connected territory gives a capture bonus: linked friendly-owned minus enemy-owned neighbours, clamped to 0–2, at 25% a step. Ownership is read at the start of the tick, so simultaneous captures do not cascade. The bonus also speeds breaches.

Friendly unopposed bodies on an owned node restore a damaged bar, up to four, at the ordinary claim rate with tempo and no bonus. Cores do not restore.

Fortress, Storehouse and Infirmary have district health in front of the claim bar: default 3000, regenerating 17 per tick only while the bar is full for the owner. Enemy claim pressure drains health first. A freshly drafted or captured district starts at zero. Their passive effects need full health. Nothing else damages structures.

## Districts

| District | Role |
|---|---|
| Empty node | Connector, territory and meeting point. |
| Core | Home, respawn point and breach target. |
| Farm | Farmers produce food. |
| Mine | Miners produce materials. |
| Forge | Smelters turn a material into metal while allocation is positive. |
| Village | Paid recruitment with optional repeat. |
| Town | Each player's first full claim pays two bodies, once. |
| Barracks | Equips drafted Warrior, Guardian, Scout, Berserker or Medic. |
| Workshop | Forges a collector minion from metal. |
| Infirmary | Local healing; Acolytes help respawns. |
| Fortress | Paid levels resist hostile claims and breaches. |
| Storehouse | Produces into a local bank that must be collected. |
| Pier | Lake bridge, friendly highway and enemy gate. |

Town bodies appear at the Town. A player's one reward is spent on their first full claim even if the population cap leaves no room, and capturing the opponent's Town can claim it.

Fortress levels go 0 to 3, bought in order for 4/8/12 materials or 1/2/3 metal; a living enemy body blocks upgrading. A healthy level 1/2/3 gives 25/40/50% resistance on itself and its owner's linked nodes, including a Core: hostile rate is divided by `1 + resistance`. Only the strongest aura applies. Losing ownership resets the level.

A healthy Infirmary heals friendly stationary units on its node every 10 ticks, on top of ordinary healing. Up to two non-combat bodies there work as Acolytes unless enemies are present; each adds 1 to the passive respawn countdown and takes 20% off paid respawns.

## Resources, production and banks

Resources are food, materials and metal; the HUD's magic is display only. Caps are 30 food, 30 materials and 10 metal.

Up to two workers per node run their own timers: Farm, Mine and Forge complete every 40, 50 and 60 ticks. Output into a full pool is lost, but a Forge spends no material when metal is full.

An owned, healthy Storehouse needs no worker: it alternates food and materials into a bank, one every 80 ticks up to 5, pausing while full.

Banks lock while the node is neutral, the owner's bar is incomplete or a standing enemy body is present. A stationary friendly body (including an idle minion) or a remote Collect order cashes one out at 5 progress per tick, 16 per unit, food then materials then metal, skipping full pools and unaffected by tempo. A lock or full pools pause progress. Cancelling resets progress unless another collector stands there. Neutralisation keeps the stock and cancels collection; full capture pays the stock to the capturer, within caps, and empties the bank.

## Recruitment and minions

Village recruitment needs no visiting worker. It costs `6 + 3N` food, N being your successful recruits, with a cooldown of that many seconds, and adds an idle base body. Cooldown, shortage, a price above the food cap, a full population or an enemy body refuse it without cost; so the ninth recruit, at 30 food, is the last affordable one.

Auto-recruit is an on/off switch per Village. It retries after production, sharing your food and rising price but keeping separate cooldowns, stays on after failure, and clears if the Village is lost.

Workshop forging costs 3 metal with a 30-tick cooldown and never repeats. The minion has 8 HP and moves at duration 2, counts toward population, walks and collects banks. It cannot claim, restore, work, equip, breach, respawn or deal damage. Enemies can kill it, permanently. Enemy minions never block banks or other actions.

## Combat and recovery

Equipping needs an idle body without a combat suit, on your owned district that permits it, a drafted suit and its food and materials cost. Warrior, Guardian, Scout and Berserker have their own fighting and movement stats; a Medic heals the most damaged friend on its node instead of attacking. Combat-suited bodies never work.

Opposing bodies on a node fight. Attackers spread across targets in priority order and strike on cooldown; ownership does not change damage.

At zero HP a body loses its suit and respawns at its Core with base stats after 50 ticks. Ordinary healing comes every 20 ticks. A paid respawn is immediate and costs `successful paid respawns + 1` food at the base price of 1, less Infirmary discounts, never below 1.

## Breaches, tempo and victory

Attackers on an undefended enemy Core fill that defender's breach bar, 4000 long, at 67/111/144/167 per tick for one to four or more attackers (defaults 50/83/108/125). Capture bonus and Fortress resistance apply; tempo does not. Without attackers it decays 200 per tick. Combat interrupts it.

A full bar scores one breach and consumes one attacker, non-combat suits first, then lowest HP; excess is discarded.

A player loses only when a new breach leaves their count at or above the threshold. It starts at 3 and drops to 1 at tick 2400 (four minutes, sudden death); the drop alone ends nothing. Simultaneous losses cancel. A balance with the breach bar disabled scores breaches on arrival against a fixed threshold.

At two and three minutes, claim rates become 150% then 200%, production speed 110% then 125%, and respawn timer speed 80% then 67%, so unassisted recovery slows. Collection, recruit cooldowns and breach rates ignore tempo.

## Eras and skins

Arenas run 0–5. Everyone owns Farm, Mine, Town, Barracks, Warrior and Guardian. Other districts and suits have a debut era, and reaching it grants nothing by itself. Ownership survives demotion, while equipped districts are limited to the current arena. Tree suits unlock by branch arena: variant 0 is a root, variants 1 and 2 sibling choices. Matchmaking keeps opponents within one arena.

District and suit stats vary by era. Districts use the placer's era (the claimer's for upgrades; fixed board districts use era 0); combat suits use their owner's fielded era. Eras 1–5 currently match era 0.

Skins are cosmetic: opponents see them, and they never change rules.

## Player actions

Move, Forge allocation, Equip, paid Respawn, Recruit, auto-recruit toggle, Fortress upgrade, Forge minion and Collect are everything a player can do. Collect may be ordered while locked and waits; an empty bank ignores it. Each action is checked when applied, so something shown as available can still be refused.
