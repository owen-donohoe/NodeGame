---
system: cloud
summary: Owns ranked allocation, player records, verified outcomes, progression settlement and disconnect discipline in UGS.
sources:
  - dotnet/NodeWarCloud/Matchmaker/
  - dotnet/NodeWarCloud/NodeWarCloud/Admin/
  - dotnet/NodeWarCloud/NodeWarCloud/AdminModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/BalanceCatalog.cs
  - dotnet/NodeWarCloud/NodeWarCloud/RefereeModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/Balances/
  - dotnet/NodeWarCloud/NodeWarCloud/Catalog/
  - dotnet/NodeWarCloud/NodeWarCloud/CloudSaveMatchRecordStore.cs
  - dotnet/NodeWarCloud/NodeWarCloud/CloudSavePlayerRecordStore.cs
  - dotnet/NodeWarCloud/NodeWarCloud/HandleModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/HandleRegistry.cs
  - dotnet/NodeWarCloud/NodeWarCloud/HandleService.cs
  - dotnet/NodeWarCloud/NodeWarCloud/InventoryPlayerStateService.cs
  - dotnet/NodeWarCloud/NodeWarCloud/InventoryRules.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchAllocation.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchDiscipline.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchEligibility.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchHistory.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchHistoryModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchHold.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchLogUpload.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchmakerAllocatorModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchRecord.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchRecordStore.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchRendezvous.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchReporting.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchReportingModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/MatchSettler.cs
  - dotnet/NodeWarCloud/NodeWarCloud/ModuleSetup.cs
  - dotnet/NodeWarCloud/NodeWarCloud/NodeWarCloud.csproj
  - dotnet/NodeWarCloud/NodeWarCloud/PlayerStateModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/ProfileViewModule.cs
  - Assets/Scripts/Backend/Shared/PlayerStatsRules.cs
  - dotnet/NodeWarCloud/NodeWarCloud/Properties/
  - dotnet/NodeWarCloud/NodeWarCloud/RankedMatchModule.cs
  - dotnet/NodeWarCloud/NodeWarCloud/ServerCatalog.cs
  - dotnet/NodeWarCloud/NodeWarCloud/WalletService.cs
verified: 01aebc96
---

# Cloud

## Purpose
Own ranked identity, results and progression through UGS Cloud Code/Cloud Save while peers run gameplay. Settle only eligible outcomes.

## Owns
- `dotnet/NodeWarCloud/`: Cloud Code modules, storage adapters, server catalog/balances, queue configuration and referee integration; target remains `dotnet/NodeWarCloud`.

## Inputs
- `EquippedRecord`, match IDs, base64 log strings and handle requests from `backend-client`: authenticated player identity comes from execution context; payloads remain untrusted.
- `AllocateRequest`/`PollRequest` from Matchmaker, used by `backend-client`: trusted callbacks supply roster and ticket build identity; player callers are refused.
- Uploaded match-log bytes through `backend-client` from `match-log`: eligibility and referee replay must validate identity, map, loadouts and results before settlement.
- `SettlementOutcome`, catalog/inventory and discipline policies from `progression`: pure rules consume server snapshots/time, without persistence.
- Content-addressed balance exports and catalog board definitions from `board`/`tooling`: only deployed known content is eligible for replay.

## Outputs
- `PlayerState` to `backend-client`: initialized protected records and validated equipment/handle changes.
- `MatchReportingResult`, `MatchResultView`, `RendezvousResult`, `LeaveMatchResult`, `PresenceResult` and `ResolveHoldResult` to `backend-client`: membership-checked lifecycle/result answers; slot 0 alone publishes the join code.
- `List<MatchHistoryEntry>` and `PublicProfileView` to `backend-client`: retained summaries and verified last-played loadouts; public profile presence is Offline.
- `RefereeVerdict` from `VerifyMatch` to `backend-client`: log consistency verdict, without ranked settlement or proof of command authorship.
- `AllocateResponse`/`PollResponse` to Matchmaker for `backend-client`: server-created match identity accompanies the assignment.

## Files
- `PlayerStateModule.cs`: account initialization/equipment endpoints.
- `ProfileViewModule.cs`: public profile endpoint.
- `HandleModule.cs`: handle mutation/public handle endpoints.
- `AdminModule.cs`: allowlisted currency/item/handle administration.
- `RefereeModule.cs`: consistency-only verification endpoint.
- `MatchmakerAllocatorModule.cs`: trusted allocation/poll callbacks.
- `MatchReportingModule.cs`: report endpoint and referee/store composition.
- `RankedMatchModule.cs`: rendezvous, connection, leave, result, presence and hold endpoints.
- `MatchHistoryModule.cs`: caller history endpoint.
- `MatchRecord.cs`: persisted roster, identity, snapshots, lifecycle, reports and outcomes.
- `MatchRecordStore.cs`: `IMatchRecordStore`, `ISettlementPlayerStore` and conditional persistence contracts.
- `MatchSettler.cs`: pure settlement wrapper, idempotent player writes, grants/clamp and history.
- `MatchEligibility.cs`: report identity/loadout/placement validation.
- `ServerCatalog.cs`: server catalog/board identity.
- `BalanceCatalog.cs`: content-addressed balance loading.
- `Catalog/`, `Balances/`: embedded content inputs.
- `NodeWarCloud.csproj`: assembly/resource build configuration.
- `ModuleSetup.cs`: dependency composition.
- Remaining module files, `Admin/`, storage adapters and `Matchmaker/`: internal authorization, handle/wallet, hold/discipline, reporting/allocation rules and deployment configuration.

## Invariants
- Server time and trusted roster/snapshots decide eligibility; client claims never choose ratings, map or winner.
- Protected player keys are client-readable/server-written. Match records, per-slot presence and logs are server-only Private custom data.
- Conditional conflicts re-read/revalidate. Commit forfeits under the match lock before player writes; one player holds one unexpired active claim.
- Settlement uses bounded settled-ID idempotency and preserves ownership. Presence writes only the caller's slot key.
- Agreed winner/end tick/hash settles; disagreement disputes; a lone accepted report may expire to void. Surrender adds no strike.

## Status
- Done: allocation, referee reporting, settlement, hold/discipline, handles/wallet/admin and profile/history endpoints exist.
- Expected: none in wave 0. Wave 6 switches referee execution to Grid.

## Pressure points
Unsigned logs allow fabricated commands; consistency verification cannot establish authorship.
Initial record creation and cross-player settlement lack a single atomic transaction.
Retention, account deletion during settlement and old referee-build support need policies.

## Tests
`NodeWarCloud.Tests` covers authorization, allocation/reporting, conflicts, partial settlement, holds and discipline; `NodeWar.Progression.Tests` guards pure rules. Live queue/Relay, deployment resources and production races require separate verification.
