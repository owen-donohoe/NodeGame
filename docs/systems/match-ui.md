---
system: match-ui
summary: In-match HUD, node sheet and panels, draft screen and end card in UI Toolkit, with legacy uGUI fallbacks and tap arbitration.
sources:
  - Assets/Scripts/Game/UI/NodeWar.MatchUI.asmdef
  - Assets/UI/Scripts/Gameplay/NodeWar.MatchUI.asmref
  - Assets/Scripts/Game/UI/CountdownUI.cs
  - Assets/Scripts/Game/UI/DraftConfirmPresenter.cs
  - Assets/Scripts/Game/UI/DraftPickUI.cs
  - Assets/Scripts/Game/UI/DraftPlacementController.cs
  - Assets/Scripts/Game/UI/DraftPlacementPreview.cs
  - Assets/Scripts/Game/UI/DraftUI.cs
  - Assets/Scripts/Game/UI/GameOverPanel.cs
  - Assets/Scripts/Game/UI/IDraftInteraction.cs
  - Assets/Scripts/Game/UI/IDraftPresenter.cs
  - Assets/Scripts/Game/UI/ICountdownPresenter.cs
  - Assets/Scripts/Game/UI/EmoteRateLimiter.cs
  - Assets/Scripts/Game/UI/Panel/
  - Assets/UI/Layouts/DraftScreen.uxml
  - Assets/UI/Layouts/GameplayHUD.uxml
  - Assets/UI/Layouts/NodeSheet.uxml
  - Assets/UI/Scripts/Gameplay/BankActionModel.cs
  - Assets/UI/Scripts/Gameplay/BankContent.cs
  - Assets/UI/Scripts/Gameplay/CoreContent.cs
  - Assets/UI/Scripts/Gameplay/DraftHandover.cs
  - Assets/UI/Scripts/Gameplay/DraftPieceInfo.cs
  - Assets/UI/Scripts/Gameplay/DraftScreenController.cs
  - Assets/UI/Scripts/Gameplay/EmotePanel.cs
  - Assets/UI/Scripts/Gameplay/EquipContent.cs
  - Assets/UI/Scripts/Gameplay/ForgeContent.cs
  - Assets/UI/Scripts/Gameplay/GameplayHUDController.cs
  - Assets/UI/Scripts/Gameplay/IndicatorLayer.cs
  - Assets/UI/Scripts/Gameplay/MatchSettingsPanel.cs
  - Assets/UI/Scripts/Gameplay/NodeActionContent.cs
  - Assets/UI/Scripts/Gameplay/NodeActionModel.cs
  - Assets/UI/Scripts/Gameplay/NodeSheet.cs
  - Assets/UI/Scripts/Gameplay/NodeSheetContent.cs
  - Assets/UI/Scripts/Gameplay/ProductionContent.cs
  - Assets/UI/Scripts/Gameplay/ProgressDial.cs
  - Assets/UI/Scripts/Gameplay/ResourceBar.cs
  - Assets/UI/Scripts/Gameplay/ResourceHudMath.cs
  - Assets/UI/Scripts/Gameplay/ResourceKind.cs
  - Assets/UI/Scripts/Gameplay/ResourceProduction.cs
  - Assets/UI/Scripts/Gameplay/ResourceRing.cs
  - Assets/UI/Scripts/Gameplay/ResourceRingColors.cs
  - Assets/UI/Scripts/Gameplay/ResourceRingMath.cs
  - Assets/UI/Scripts/Gameplay/ResourceVisibility.cs
  - Assets/UI/Scripts/Gameplay/SheetResourceMath.cs
  - Assets/UI/Scripts/Gameplay/SheetResourceReadout.cs
  - Assets/UI/Styles/Draft.uss
  - Assets/UI/Styles/HUD.uss
  - Assets/UI/Styles/NodeSheet.uss
verified: e4776c89
---

# Match UI

## Purpose
Lets players read the match and draft, inspect districts and issue node actions without UI writing simulation state.

## Owns
- `Game/UI/` (`NodeWar.MatchUI`); selection/worldspace presentation belongs to `world-view`.
- `Assets/UI/Scripts/Gameplay/` except `CommandEligibility` (`commands`); the HUD, node sheet and draft layouts and styles.
- Gameplay scripts join MatchUI through an asmref; shared tween extensions come from `DOTween.Modules`.

## Inputs
- `SimulationState`, `GameBalanceData` from `simulation`: read only; resources, production and bank state from `economy`.
- `InputBuffer`, `CommandEligibility` from `commands`: the only way to act.
- `ITickProvider`, `IControlledPlayerSource` and `IEmoteChannel` from `contracts`, wired by `match-flow`; selection from `input` and camera from `world-view`.
- `DraftState` and required `IDraftInteraction` from `draft`: presenters read state and forward placement requests.
- Taps, gesture blocking, camera and settings events from `input`.
- Indicator output and settings, district art, display facts from `world-view`.
- Connection status, hold title/line/action, ranked headline/detail/gain, local arena and end requests projected by `match-flow`; no Backend DTOs cross into UI.
- `IGameSettingsStore` and controls schemas from `settings`; `LoadoutIds` from `contracts`; theme, district definitions, toggles and icons from `ui-art`.

## Outputs
- `GameCommand`s to `commands`: eligibility checked, stamped with the issuing tick, never sent from a stale binding.
- `GameplayHUDController` events `HoldActionClicked`, `SurrenderConfirmed`, `ReturnToLobby` to `match-flow`: requests only; ranked results are not decided here.
- `IDraftPresenter` placements and pending-placement query to `draft`: reports what is on screen, no rules.
- `NodePanelManager` (`OpenForNode`, `ClosePanel`, `NodeInspected`, `SetSuppressed`) to `input`, `world-view`: tap arbitration, even when panels are hidden.
- Settings writes through `IGameSettingsStore`; live view-setting changes to `world-view`.
- `ShowHold(string title, string line, string action)`, `ShowRankedResult(string headline, string detail, bool gain)` and `ResourceVisibility.SetLocalArena(int arena)` accept Session projections.

## Files
- `GameplayHUDController`: HUD root; `Initialize` plus `Bind*`, countdown, end card, ranked result, hold and connection banners, surrender.
- `NodeSheet`, `NodeSheetContent` and `*Content`: per-district sheet; `Send` is the single command point.
- `*Model`: pure action eligibility; district facts come from `world-view`.
- `NodePanelManager`, `DistrictPanelPolicy` (`HasSheet` picks Toolkit): legacy panels and arbitration; rest of `Panel/` is uGUI display.
- `DraftScreenController`, `DraftUI` (uGUI): the two `IDraftPresenter`s; `Draft*` helpers cover drag, preview, handover.
- `IndicatorLayer`, `EmotePanel`, `MatchSettingsPanel`, `GameOverPanel`, `CountdownUI`: overlays.
- `Resource*`, `SheetResource*`, `ProgressDial`: gauges and pure fill, cap, production, visibility maths.

## Invariants
- UI never writes `SimulationState`; a detached sheet, district change or rollback rejects the action.
- Exactly one draft presenter is active; neither stack assumes it runs.
- `GameManager.useUIToolkitHUD` and `useUIToolkitDraft` are independent scene values. The Toolkit HUD hides legacy UI only after successful initialization; missing roots fall back.
- Hiding legacy HUD preserves the arbitration root. Decorative layers never swallow board input.
- The HUD clones its PanelSettings for scaling and restores them on disable.
- Saved mute overrides match-local mute.

## Status
- Done: HUD, node sheets, draft screen, emotes, in-match settings and surrender, end and ranked cards. Magic is display only; Town has no actions.
- Done: frozen draft/player/settings interfaces replace Session, DebugTools and Lobby dependencies; Backend presentation enters as values. `NodePanelManager` implements `INodeInspector` and `INodeInspectionSource`.
- Done: `NodeWar.MatchUI` enforces the allowed presentation references across both source folders.

## Pressure points
Three UI trees and two scene toggles multiply verification.
uGUI draft is mouse-only; uGUI HUD lacks the hold overlay.
Node-sheet camera clearance still depends on legacy panels.

## Tests
`NodeWar.View.Tests` (HUD and gauge maths, draft handover, required XML names) and `NodeWar.Lobby.Tests` (eligibility, bank and node actions, district facts). `compile-check` types controllers. Setup: `Tools > Node War > Set Up UI Toolkit HUD` / `Draft`. Touch, safe areas, overlays and wiring need the Editor or a device.
