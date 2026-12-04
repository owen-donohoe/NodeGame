---
system: economy
summary: Resources, production, district behaviours, banks, recruiting, minions and balance data inside deterministic match rules.
sources:
  - Assets/Scripts/Game/Simulation/BankRules.cs
  - Assets/Scripts/Game/Simulation/DistrictHealth.cs
  - Assets/Scripts/Game/Simulation/GameBalanceData.cs
  - Assets/Scripts/Game/Simulation/NodeActionRules.cs
  - Assets/Scripts/Game/Simulation/PierGate.cs
verified: 401b706d
---

# Economy

## Purpose
Turn territory and living workers into resources, bodies and defensive effects. Its read-only eligibility keeps UI prices, automatic actions and command validation in agreement.

## Owns
- The files below, in `Assets/Scripts/Game/Simulation/`; assembly `NodeWar.Simulation`. The tick passes that run these rules are in `simulation`'s `GameSimulation`.

## Inputs
- `SimulationState` from `simulation`: current tick's state, resources never negative, era arrays indexed by enum value (short or missing means era 0).
- Balance asset data from `board` (`Config/GameBalance`): a `GameBalanceData` that passes `CoreRulesValid`, `FortressStatsValid` and `BankTuningValid`.
- Spending and node actions from `commands`: `CommandProcessor` calls eligibility here before mutating.

## Outputs
- `GameBalanceData` (globals, `SuitStats[]`, `DistrictStats[]` keyed by type and era) to `simulation`, `board`, `commands`, `bots`, `match-ui`, `lobby-ui`, `world-view`, `match-log`, `cloud`, `backend-client`: `GetSuitStats`/`TryGetSuitStats` and `GetDistrictStats` fall back to era 0; missing suit stats refuse equip; missing district stats mean no effect.
- `NodeActionRules.CanRecruit`, `CanForgeMinion`, `CanSetAutoRecruit`, `CanUpgradeFortress`, `CountPopulation`, `IsBody`, `HasLivingEnemyAtNode` to `commands`, `match-ui`, `bots`, `world-view`: read-only; recruit and forge give a refusal enum. Population counts the dead, not the consumed; `IsBody` excludes Minion.
- `BankRules` (`Locked`, `CanCollect`, `CollectionState`, `TickCollection`, `CanProduce`, `PayBank`) to `simulation`, `commands`, `match-ui`, `world-view`: `TickCollection` returns a node struct the simulation writes back; UI only reads.
- `DistrictHealth.Healthy` to `simulation`, `match-ui`: true only at full health, or when the district has no health.
- `PierGate.IsEnemyPier` and `BlocksDeparture` to `simulation`, `commands`, `world-view`: the one departure rule.
- Price and cap helpers (`TryRecruitCostAndCooldown`, `TryForgeReadyTick`, `PaidRespawnCost`, `ClampResource`, `AddResource`) to `commands`, `match-ui`: invalid tuning refuses rather than yielding a free action.

## Files
- `GameBalanceData.cs`: tuning structs, lookups, validation, price and cap arithmetic, suit/district category rules.
- `NodeActionRules.cs`: node action eligibility, population and body predicates.
- `BankRules.cs`: Storehouse bank production, locking, collection and payout.
- `DistrictHealth.cs`: passive-effect health gate.
- `PierGate.cs`: enemy Pier departure and claimer-slot rule.

## Invariants
- Food, materials and metal are the only simulation resources; a positive cap clamps every start and gain, a nonpositive cap is uncapped.
- UI never copies eligibility or prices.
- Combat suits never work; minions never count as bodies.
- Health-gated effects use `DistrictHealth.Healthy`; ownership change resets district health, recruit readiness and repeat, Fortress level and collection.
- Mutable fields are state (hashed, copied); tuning fields are in `board`'s `BalanceHasher`.

## Status
- Done: direct production, Forge conversion, Storehouse banks, Village recruit and auto-recruit, Town bonus, Workshop minions, Fortress levels, Infirmary, Pier gate, era stats.
- Expected: none in wave 0. `NodeWar.Grid` waves build the successor; wave 6 deletes the node model.

## Pressure points
- Rules span tick passes, command mutation and helpers, so ownership resets and health gating are easy to apply incompletely.
- Forge allocation gates conversion but reserves nothing.
- Installed balance is a static; retired tuning fields stay serialised and hashed.

## Tests
`dotnet test dotnet/NodeWar.sln`: bank, recruit, Town, Fortress, Infirmary, minion, cap, tempo, balance-hasher and release-content tests, plus scripted core and bank scenarios through lockstep and replay. They cannot see action panels or world art in Unity.
