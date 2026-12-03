---
system: backend-client
summary: Provides account-scoped async services and ranked flow controllers for Unity UI and match lifecycle callers.
sources:
  - Assets/Scripts/Backend/BackendServices.cs
  - Assets/Scripts/Backend/GameServices.cs
  - Assets/Scripts/Backend/NetworkServicesAdapter.cs
  - Assets/Scripts/Backend/NodeWar.Backend.asmdef
  - Assets/Scripts/Backend/Editor/
  - Assets/Scripts/Backend/PendingRankedReports.cs
  - Assets/Scripts/Backend/Shared/AccountService.cs
  - Assets/Scripts/Backend/Shared/DisconnectHold.cs
  - Assets/Scripts/Backend/Shared/InventoryService.cs
  - Assets/Scripts/Backend/Shared/MatchHistoryService.cs
  - Assets/Scripts/Backend/Shared/SocialService.cs
  - Assets/Scripts/Backend/Shared/ProfileService.cs
  - Assets/Scripts/Backend/Shared/PlayerStatsRules.cs
  - Assets/Scripts/Backend/UgsProfileService.cs
  - Assets/Scripts/Backend/Shared/GuildService.cs
  - Assets/Scripts/Backend/Shared/GuildPolicies.cs
  - Assets/Scripts/Backend/Shared/MatchReportService.cs
  - Assets/Scripts/Backend/Shared/MatchReportTypes.cs
  - Assets/Scripts/Backend/Shared/NodeWar.Backend.Shared.asmdef
  - Assets/Scripts/Backend/Shared/PlayerState.cs
  - Assets/Scripts/Backend/Shared/PlayerStateLogic.cs
  - Assets/Scripts/Backend/Shared/PlayerStateService.cs
  - Assets/Scripts/Backend/Shared/PresenceHeartbeat.cs
  - Assets/Scripts/Contracts/ProtocolVersion.cs
  - Assets/Scripts/Backend/Shared/RankedMatchTypes.cs
  - Assets/Scripts/Backend/Shared/RankedQueuePresenter.cs
  - Assets/Scripts/Backend/Shared/RankedQueueService.cs
  - Assets/Scripts/Backend/Shared/RankedRendezvous.cs
  - Assets/Scripts/Backend/Shared/RankedResultTracker.cs
  - Assets/Scripts/Backend/Shared/RememberGuard.cs
  - Assets/Scripts/Backend/UgsAccountService.cs
  - Assets/Scripts/Backend/UgsInventoryService.cs
  - Assets/Scripts/Backend/UgsMatchHistoryService.cs
  - Assets/Scripts/Backend/UgsMatchReportService.cs
  - Assets/Scripts/Backend/UgsPlayerStateService.cs
  - Assets/Scripts/Backend/UgsRankedMatchService.cs
  - Assets/Scripts/Backend/UgsRankedQueueService.cs
verified: f8f499e6
---

# Backend client

## Purpose
Provide account-scoped async services and ranked orchestration to Unity callers, with local fakes for tests and Editor work.

## Owns
- `Assets/Scripts/Backend/` adapters, service composition, pending uploads and Shared service contracts/records/controllers; catalog and eligibility policy belongs to `progression`.
- Runtime assemblies are `NodeWar.Backend.Shared` and `NodeWar.Backend`; operator/export tools compile in Editor-only Backend assemblies.

## Inputs
- `PlayerState`, `MatchReportingResult`, `RendezvousResult`, `MatchResultView` and presence/hold responses from `cloud`: authenticated server answers carry account authority; calls may refuse or throw.
- `byte[]` match logs from `match-log`, routed by `match-flow`: ranked uploads carry the owning player ID and match ID.
- `ILocalLoadoutSource` and `IBuildIdentitySource` through `BackendServices.Bind`: composition supplies both before fake-profile or UGS-queue construction; missing sources throw. Choices belong to the current account; identity is read when enqueueing.
- Catalog IDs and inventory/rank policies from `progression`: persisted IDs and eligibility semantics are shared with the server.

## Outputs
- `IAccountService`, `IPlayerStateService`, `IInventoryService`, `IHandleService`, `IMatchReportService`, `IMatchHistoryService`, `IProfileService`, `ISocialService` and `IGuildService` to `lobby-ui`: asynchronous account/data operations; Social/Guild provide local data.
- `IRankedQueueService`, `RankedQueuePresenter` and `RankedRendezvous` to `lobby-ui`: queue preflight, cancellation, bot acceptance and ordered server roster/connection handoff.
- `DisconnectHold`, `PresenceHeartbeat` and `RankedResultTracker` to `match-flow`/`match-ui`: server-backed hold/result states; observers do not decide ranked outcomes.
- `PlayerState` via `LastKnownState`/`StateChanged` to `lobby-ui` and `match-flow`: cache exposes accepted inventory-bearing state only for the current account.
- Authenticated endpoint calls and versioned queue tickets to `cloud`: reports are base64-encoded; non-ranked matches do not upload ranked reports.
- `NetworkServicesAdapter : INetworkServices` to transport composition: delegates authentication readiness and simulated outages without a Net dependency.

## Files
- `BackendServices.cs`: service selection and accepted-state cache; builds use UGS, Editor can select fakes.
- `GameServices.cs`: UGS initialization/authentication readiness and environment selection.
- `NetworkServicesAdapter.cs`: transport-facing readiness/outage port; `BackendServices.Bind` accepts the build/loadout sources.
- `PendingRankedReports.cs`: player-scoped persistent log retry queue; exceptions retain files, any server answer removes them.
- `Ugs*Service.cs`: async Unity platform adapters for Shared interfaces.
- `Shared/AccountService.cs`: account identity/link/switch port and local implementation.
- `Shared/PlayerStateService.cs`: state/handle ports and state defaults.
- `Shared/InventoryService.cs`: equipment port and local implementation.
- `Shared/PlayerState.cs`: account record DTOs.
- `Shared/RankedMatchTypes.cs`: ranked lifecycle/result DTOs and service port.
- `Shared/MatchReportTypes.cs`: report result DTOs.
- `Shared/MatchReportService.cs`: report port and local implementation.
- `Shared/MatchHistoryService.cs`: history service/read model.
- `Shared/ProfileService.cs`: public profile service/read model.
- `Shared/SocialService.cs`: social service and sample data.
- `Shared/GuildService.cs`: guild service and sample data.
- `Shared/RankedQueueService.cs`: ticket service/status port.
- `Shared/RankedQueuePresenter.cs`: queue view orchestration.
- `Shared/RankedRendezvous.cs`: ordered connection handoff port/controller.
- `Shared/DisconnectHold.cs`: hold controller/status.
- `Shared/PresenceHeartbeat.cs`: reachability and server decision events.
- `Shared/RankedResultTracker.cs`: result polling/status.
- Remaining Shared helpers and Editor tools: internal guards, display policies and service/admin setup.

## Invariants
- UI consumes returned authority; no optimistic inventory/rating grants.
- Async results never cross account boundaries. Link conflicts require explicit account switching, never a progress merge.
- Fakes simulate responses, not production settlement or races.
- Cancellation precedes accepted bot launch. Recording events cannot mutate simulation.

## Status
- Done: UGS adapters, account-safe cache, local fakes, ranked controllers and pending-report retries exist.
- Done: stream C consumes I/L, provides network-services port R, and creates Backend runtime/Editor assemblies. Runtime Backend references neither Lobby, Net nor Config; Lobby binds the sources/adapters.

## Pressure points
Platform calls lack a universal timeout/retry policy; failed pending uploads can accumulate.
Shared DTO changes require coordinated client/server serialization.
Replay download/viewer services are absent.

## Tests
`NodeWar.Lobby.Tests` guards presenters, fakes, account/cache rules and shared policies; `NodeWarCloud.Tests` guards server contracts. Compile-check covers Unity adapters. Browser authentication, live queues/Relay and scene wiring require manual checks.
