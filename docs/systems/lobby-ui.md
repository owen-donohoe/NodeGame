---
system: lobby-ui
summary: Presents account, loadout and ranked entry flows while keeping local preferences separate from server progression.
sources:
  - Assets/Scripts/Lobby/NodeWar.Lobby.asmdef
  - Assets/UI/Scripts/NodeWar.Lobby.asmref
  - Assets/Legacy/
  - Assets/Scripts/Contracts/LoadoutData.cs
  - Assets/Scripts/Lobby/Data/LoadoutMatchSetup.cs
  - Assets/Scripts/Lobby/Data/LoadoutRecord.cs
  - Assets/Scripts/Lobby/Data/LoadoutTypes.cs
  - Assets/Scripts/Lobby/Data/PlayerProfileData.cs
  - Assets/Scripts/Lobby/Data/SuitDefinition.cs
  - Assets/Scripts/Lobby/LobbyManager.cs
  - Assets/Scripts/Lobby/PlayerProfile.cs
  - Assets/Scripts/Lobby/TrophyBarLogic.cs
  - Assets/UI/Layouts/HomePage.uxml
  - Assets/UI/Layouts/LobbyRoot.uxml
  - Assets/UI/Layouts/PlayPopup.uxml
  - Assets/UI/Layouts/ProfilePage.uxml
  - Assets/UI/Layouts/SettingsPage.uxml
  - Assets/UI/Layouts/ShopPage.uxml
  - Assets/UI/Layouts/SocialPage.uxml
  - Assets/UI/Layouts/WorkshopPage.uxml
  - Assets/UI/Resources/Lobby/
  - Assets/UI/Scripts/AsyncState.cs
  - Assets/UI/Scripts/AsyncStateView.cs
  - Assets/UI/Scripts/BadgeBoard.cs
  - Assets/UI/Scripts/ClaimPanel.cs
  - Assets/UI/Scripts/ClaimRequest.cs
  - Assets/UI/Scripts/CrateOpeningSequence.cs
  - Assets/UI/Scripts/CrateScreen.cs
  - Assets/UI/Scripts/ShopResets.cs
  - Assets/UI/Scripts/ShopCountdown.cs
  - Assets/UI/Scripts/ShopSnap.cs
  - Assets/UI/Scripts/ShopProjection.cs
  - Assets/UI/Scripts/GuildPage.cs
  - Assets/UI/Scripts/GuildChatScreen.cs
  - Assets/UI/Scripts/GuildDataView.cs
  - Assets/UI/Scripts/GuildViews.cs
  - Assets/UI/Scripts/GuildSheetHost.cs
  - Assets/UI/Scripts/GuildReportScreen.cs
  - Assets/UI/Scripts/LobbyScrollbars.cs
  - Assets/UI/Scripts/LobbyMouseDrag.cs
  - Assets/UI/Scripts/LobbyDragMath.cs
  - Assets/UI/Scripts/LobbyDeepLink.cs
  - Assets/UI/Scripts/LobbyOverlayRouter.cs
  - Assets/UI/Scripts/LobbyPageID.cs
  - Assets/UI/Scripts/LobbyRouteStack.cs
  - Assets/UI/Scripts/LobbyElementMotion.cs
  - Assets/UI/Scripts/SwipeDecision.cs
  - Assets/UI/Scripts/AccountFlow.cs
  - Assets/UI/Scripts/AccountLinkPrompt.cs
  - Assets/UI/Scripts/Settings/
  - Assets/UI/Scripts/ControlsPanel.cs
  - Assets/Scripts/Settings/ControlsViewModel.cs
  - Assets/UI/Scripts/EraChips.cs
  - Assets/UI/Scripts/HomePage.cs
  - Assets/UI/Scripts/HomeModeDisplay.cs
  - Assets/UI/Scripts/LobbyMode.cs
  - Assets/UI/Scripts/LobbyModeCategory.cs
  - Assets/UI/Scripts/LobbyModePicker.cs
  - Assets/UI/Scripts/LobbyPlayFlow.cs
  - Assets/UI/Scripts/LanRoomState.cs
  - Assets/UI/Scripts/LanRoomSheet.cs
  - Assets/UI/Scripts/RoomView.cs
  - Assets/UI/Scripts/QueueSearchPolicy.cs
  - Assets/UI/Scripts/TeammateInviteRoster.cs
  - Assets/UI/Scripts/TeammateInviteSheet.cs
  - Assets/UI/Scripts/PrivateLobbyModel.cs
  - Assets/UI/Scripts/PrivateLobbyPanel.cs
  - Assets/UI/Scripts/MatchLauncherPrivateLobby.cs
  - Assets/UI/Scripts/PartyWaitModel.cs
  - Assets/UI/Scripts/PartyWaitScreen.cs
  - Assets/UI/Scripts/RecentOpponentList.cs
  - Assets/UI/Scripts/StageSlotMap.cs
  - Assets/UI/Scripts/WorkshopStageBinding.cs
  - Assets/UI/Scripts/LobbyCurrencyNames.cs
  - Assets/UI/Scripts/LobbyBadgeDot.cs
  - Assets/UI/Scripts/LobbyOverlayPanel.cs
  - Assets/UI/Scripts/LocalCrateInventory.cs
  - Assets/UI/Scripts/StageLoadoutTypes.cs
  - Assets/Scripts/Lobby/Stage/
  - Assets/UI/Scripts/LoadoutCatalog.cs
  - Assets/UI/Scripts/LoadoutChoices.cs
  - Assets/UI/Scripts/LoadoutEditor.cs
  - Assets/UI/Scripts/LoadoutInfoModel.cs
  - Assets/UI/Scripts/StatHistogram.cs
  - Assets/UI/Scripts/LoadoutRules.cs
  - Assets/UI/Scripts/LoadoutScreenModel.cs
  - Assets/UI/Scripts/LoadoutPresets.cs
  - Assets/UI/Scripts/LoadoutBrowse.cs
  - Assets/UI/Scripts/LobbyBackdrop.cs
  - Assets/UI/Scripts/LobbyChrome.cs
  - Assets/UI/Scripts/LobbyContextMenu.cs
  - Assets/UI/Scripts/LobbyPage.cs
  - Assets/UI/Scripts/LobbyPushPage.cs
  - Assets/UI/Scripts/LobbySheet.cs
  - Assets/UI/Scripts/LobbyToast.cs
  - Assets/UI/Scripts/LobbyUIController.cs
  - Assets/UI/Scripts/LongPressManipulator.cs
  - Assets/UI/Scripts/MatchLauncher.cs
  - Assets/UI/Scripts/MatchLauncherConnection.cs
  - Assets/UI/Scripts/NavigationController.cs
  - Assets/UI/Scripts/PlaceholderPage.cs
  - Assets/UI/Scripts/PlayPopup.cs
  - Assets/UI/Scripts/ProfileViews.cs
  - Assets/UI/Scripts/PlayerPanelPolicy.cs
  - Assets/UI/Scripts/SearchingScreen.cs
  - Assets/UI/Scripts/MultiplayerSheet.cs
  - Assets/UI/Scripts/ProfilePage.cs
  - Assets/UI/Scripts/ProfileStatsFormat.cs
  - Assets/UI/Scripts/FriendPresenceOrder.cs
  - Assets/UI/Scripts/PlayerCardViews.cs
  - Assets/UI/Scripts/RankDisplay.cs
  - Assets/UI/Scripts/RankedQueueViewElement.cs
  - Assets/UI/Scripts/SceneTransition.cs
  - Assets/UI/Scripts/SettingsPage.cs
  - Assets/UI/Scripts/ShopPage.cs
  - Assets/UI/Scripts/SocialPage.cs
  - Assets/UI/Scripts/HistoryOpponentNames.cs
  - Assets/UI/Scripts/SegmentedSwitch.cs
  - Assets/UI/Scripts/SegmentedSwitchMath.cs
  - Assets/UI/Scripts/UnlockState.cs
  - Assets/UI/Scripts/WorkshopInventorySession.cs
  - Assets/UI/Scripts/WorkshopPage.cs
verified: f8f499e6
---

# Lobby UI

## Purpose
Present account, loadout and match entry while separating local preferences from server progression.

## Owns
- `Assets/Scripts/Lobby/`, `Assets/Legacy/Lobby/`, lobby scripts in `Assets/UI/Scripts/` excluding `Art/` and `Gameplay/`, lobby layouts/resources and settings widgets.
- Runtime code compiles in `NodeWar.Lobby`; UI and Legacy folders join through asmrefs. Stage preview tools compile in `NodeWar.Lobby.Editor`.

## Inputs
- `PlayerState`, `AccountInfo`, `PublicProfileView` and async service results from `backend-client`: accepted records belong to the requesting account; operations may refuse or throw.
- `LoadoutCapacityPolicy`, `SuitTree`, `RankTable` and catalog IDs from `progression`: IDs are stable; current arena governs equipment eligibility.
- `MatchConnection` and transport progress from `netcode`: ranked roster and slot order come from server rendezvous.
- Shared art/theme from `ui-art` and stage rendering from `world-view`: presentation has no account or simulation authority.

## Outputs
- Frozen `LoadoutData`/`LoadoutRecord` and launch choices to `match-flow`, through `MatchConnection` in `netcode`: equipment is resolved and launch completeness rechecked; remote canonical shapes are preserved.
- `DraftPoolEntry[]` and chosen suit/district IDs to `draft`: normalized detached choices retain slot order and exclude invalid/duplicate pieces.
- `IGameSettingsStore` and `ILocalLoadoutSource` through `PlayerProfile` to settings consumers and `backend-client`: preferences persist independently of server progression; loadouts are detached.
- `LobbyManager.Awake` binds Backend identity/loadout sources and `WaterQuality` after profile creation. Launchers inject `NetworkServicesAdapter` before starting transports.
- Queue/account/equip requests to `backend-client`: UI displays accepted responses and rejects stale account/selection responses.

## Files
- `LobbyManager.cs`: profile bootstrap, Toolkit/legacy choice and match launch.
- `PlayerProfile.cs`: local profile/settings/loadout persistence; exposes settings and save operations.
- `Contracts/LoadoutData.cs`: shared detached canonical slot normalization.
- `Data/LoadoutRecord.cs`: persisted loadout schema; preserves `nodeIDs` identity.
- `Data/LoadoutTypes.cs`: lobby/type conversion and accepted equipment overlay.
- `Data/LoadoutMatchSetup.cs`: chosen loadout to draft pools/type arrays.
- `Data/PlayerProfileData.cs`: local preference/save schema.
- `Art/DistrictDefinition.cs` in `ui-art`: authored district presentation definition.
- `Data/SuitDefinition.cs`: authored suit presentation definition.
- `TrophyBarLogic.cs`: rank progress presentation.
- `MatchLauncher.cs` and its connection/private-lobby companions: frozen launch, Relay/LAN and rendezvous adapters.
- `SceneTransition.cs`: scene transition presentation.
- `Settings/ControlsViewModel.cs`: settings-assembly row policies; UI settings widgets stay in Lobby.
- Remaining top-level UI scripts, `Lobby/Stage/`, layouts/resources and Legacy panels: internal navigation, overlays, Workshop, account, shop, social/guild and room presentation.

## Invariants
- Backend owns rank/inventory; preview never equips. Async responses cannot redraw another account or selection.
- Local changes never resize opponents' decks. Canonical arrays retain blanks; launch gates share completeness rules.
- Overlays register cleanup with the route stack. Placeholders never claim delivery or match success.
- Scene values select the active UI tree; both stacks must compile.

## Status
- Done: Toolkit lobby and legacy fallback, local profile, loadout editor, ranked queue/rendezvous, private/LAN 1v1 launch and local bot fallback exist.
- Done: shared types/art are extracted; profile ports S/L, Backend adapters, build identity and Lobby water settings are wired. Standalone stage water receives always-ready shore readiness.
- Done: Lobby and its Editor tools have assembly boundaries; Legacy and top-level UI scripts share Lobby through asmrefs.

## Pressure points
Social/guild and invitation delivery include local placeholders.
Four-seat room layouts still launch only 1v1; LAN transports one remote peer.
Animation, device input and real peer handoff need manual verification.

## Tests
`NodeWar.Lobby.Tests` covers loadouts, routes, queue/invite/room policies, claims and presentation math. Compile-check covers Unity adapters; neither establishes rendering, scene wiring or live transport.
