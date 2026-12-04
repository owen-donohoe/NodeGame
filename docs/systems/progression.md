---
system: progression
summary: Defines hidden rating, visible arena rank, catalog identity, inventory eligibility and deterministic settlement rules.
sources:
  - Assets/Scripts/Contracts/NodeWar.Contracts.asmdef
  - Assets/Scripts/Backend/Shared/NodeWar.Backend.Shared.asmdef
  - dotnet/NodeWar.Progression/
  - Assets/Scripts/Backend/Catalog/
  - Assets/Scripts/Contracts/CatalogIds.cs
  - Assets/Scripts/Contracts/CatalogKeys.cs
  - Assets/Scripts/Contracts/LoadoutShapePolicy.cs
  - Assets/Scripts/Backend/Shared/ContentTable.cs
  - Assets/Scripts/Backend/Shared/InventoryClamp.cs
  - Assets/Scripts/Backend/Shared/LoadoutCapacityPolicy.cs
  - Assets/Scripts/Backend/Shared/RankTable.cs
  - Assets/Scripts/Backend/Shared/SuitTree.cs
  - Assets/Scripts/Backend/Shared/DistrictMigration.cs
verified: f8f499e6
---

# Progression

## Purpose
Share rating, visible rank, catalog identity and inventory eligibility between server settlement, client displays and local tooling, outside gameplay authority.

## Owns
- `dotnet/NodeWar.Progression/`: pure netstandard rating, rank, catalog and settlement library.
- `Assets/Scripts/Backend/Catalog/` Editor authoring/export and Shared catalog/rank/tree/capacity/clamp/migration policies.
- Assemblies: `dotnet/NodeWar.Progression`, `NodeWar.Backend.Shared` and `NodeWar.Contracts` for shared shape/ID contracts. Catalog tools compile in `NodeWar.Backend.Catalog.Editor`; the authored catalog asset stays in runtime Backend.

## Inputs
- `SettlementInput` from `cloud`: exactly two trusted pre-match player snapshots, winner 0/1 and server-supplied Unix time; voids never call settlement.
- `InventoryRecord`, arena and equipped IDs from `cloud`/`backend-client`: persisted identities must follow shared catalog schema; callers retain account/persistence authority.
- `CatalogDefinition` from `tooling`: authoring entries must pass catalog shape and identity validation before export.
- Suit/district numeric identities from `simulation`: explicit mappings preserve persisted keys independently of enum names.

## Outputs
- `SettlementOutcome` to `cloud`: both players update against decayed pre-match ratings, with rank, signed RR delta and promotion/demotion flags; no I/O or clock access.
- `DisconnectPenaltyState` to `cloud`: pure decay/strike/non-report calculation using caller time; persistence stays server-owned.
- `CatalogIds`, `CatalogKeys`, `ContentTable`, `SuitTree`, `RankTable` and `LoadoutCapacityPolicy` to `backend-client`/`lobby-ui`: shared stable identity, display thresholds, ownership/availability and canonical three-suit/five-district capacity.
- Clamped/migrated `InventoryRecord` to `cloud`/`backend-client`: ownership survives demotion while equipped choices follow current-arena eligibility.
- Validated catalog JSON to `cloud` through `tooling`: IDs cannot be deleted or reused; retirement preserves identity.
- Eligible variant indices through `lobby-ui` to `draft`/`board`: gameplay balance selects eras; skins remain cosmetic.

## Files
- `Glicko2.cs`: `Rating`, `Glicko2Config` and hidden rating update/decay/expectation.
- `RankPoints.cs`: `RankConfig` tuning and signed RR movement.
- `Arenas.cs`: rank state, arena configuration and transitions.
- `MatchSettlement.cs`: `SettlementInput`/`SettlementOutcome` and pure pairwise settlement.
- `DisconnectPenalty.cs`: pure discipline state transitions.
- `Catalog.cs`: catalog schema, uniqueness and retirement validation.
- `EraUnlocks.cs`: generic era eligibility/grants.
- `Contracts/CatalogIds.cs` and `CatalogKeys.cs`: persisted ID construction/parsing and numeric/lobby mappings.
- `Shared/ContentTable.cs`: starter/debut policies.
- `Shared/SuitTree.cs`: branching suit availability/ownership.
- `Shared/RankTable.cs`: shared rank thresholds/names.
- `Shared/LoadoutCapacityPolicy.cs`: inventory usability and forwarding to Contracts' `LoadoutShapePolicy` for canonical capacities/default locks.
- `Shared/InventoryClamp.cs`: demotion-safe equipment/fallback ownership.
- `Shared/DistrictMigration.cs`: saved inventory/deck migration.
- `Catalog/CatalogDefinition.cs`: authored catalog asset/entry schema.
- `Catalog/Editor/CatalogTools.cs`: generation/validation/server JSON export.

## Invariants
- Persisted IDs are never renamed/reused; retired identities remain reserved.
- Ownership survives demotion. Automatic grants supply starters only; generic era grants do not drive server rewards.
- Suit-tree unlock arena differs from variant number; ownership alone does not authorize equipment.
- Server rating doubles never enter simulation. Skins never affect state/hash.
- Current arena governs equipment; highest arena governs reached-content ownership. Server/display thresholds agree.

## Status
- Done: pure Glicko-2/RR/settlement, catalog checks, shared tree/capacity/clamp/migration and discipline rules exist.
- Done: shared shape/ID contracts compile in Contracts, policies in Backend.Shared and catalog exports in an Editor-only assembly.

## Pressure points
Catalog generation uses six generic eras while tree suits use branch variants.
Non-starter acquisition awaits crates or admin grants; demoted future bases retain dormant roots.
Rank tuning, arena names and content tables remain placeholders.

## Tests
`NodeWar.Progression.Tests` covers pure rating/rank/catalog/settlement/discipline. `NodeWar.Lobby.Tests` covers shared IDs/tree/clamp/migration/capacity; `NodeWarCloud.Tests` guards eligibility and threshold agreement. Unity catalog export and Workshop layout need Editor verification.
