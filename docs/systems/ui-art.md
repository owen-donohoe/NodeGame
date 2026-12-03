---
system: ui-art
summary: Shared UI theme, icons, tokens and reusable UI Toolkit components, with procedural fallbacks for missing art.
sources:
  - Assets/Scripts/Lobby/Stage/StageArt.cs
  - Assets/Scripts/Lobby/Stage/StagePaperArt.cs
  - Assets/Scripts/Lobby/Stage/PaperRasterizer.cs
  - Assets/UI/Editor/UIArtThemeIconEntryDrawer.cs
  - Assets/UI/Fonts/
  - Assets/UI/Resources/UIArtTheme.asset
  - Assets/UI/Scripts/ItemFamily.cs
  - Assets/UI/Scripts/ItemTint.cs
  - Assets/UI/Scripts/ProfileViews.cs
  - docs/style-guide.md
  - Assets/UI/Resources/Lobby/
  - Assets/UI/Scripts/MkCard.cs
  - Assets/UI/Scripts/Settings/
  - Assets/UI/Scripts/MkPanel.cs
  - Assets/UI/Scripts/MkSheet.cs
  - Assets/UI/Scripts/LobbyMotion.cs
  - Assets/UI/Scripts/SegmentedSwitch.cs
  - Assets/UI/Scripts/SegmentedSwitchMath.cs
  - Assets/UI/Scripts/LobbyToggle.cs
  - Assets/UI/Scripts/LobbyElementMotion.cs
  - Assets/UI/Scripts/MkPlayerRow.cs
  - Assets/UI/Scripts/PaperCard.cs
  - Assets/UI/Scripts/PaperButton.cs
  - Assets/UI/Scripts/PaperMath.cs
  - Assets/UI/Scripts/InkPen.cs
  - Assets/UI/Scripts/LobbyIcon.cs
  - Assets/UI/Scripts/LobbyIconContext.cs
  - Assets/UI/Scripts/LobbyIconKind.cs
  - Assets/UI/Scripts/LobbyIconUsage.cs
  - Assets/UI/Scripts/UIArtLookup.cs
  - Assets/UI/Scripts/UiArtMath.cs
  - Assets/UI/Scripts/UIArtTheme.cs
  - Assets/UI/Scripts/UiRequired.cs
  - Assets/UI/Scripts/UiRequiredNames.cs
  - Assets/UI/Styles/Components.uss
  - Assets/UI/Styles/Home.uss
  - Assets/UI/Styles/Lobby.uss
  - Assets/UI/Styles/Profile.uss
  - Assets/UI/Styles/RankedQueue.uss
  - Assets/UI/Styles/SceneTransition.uss
  - Assets/UI/Styles/Settings.uss
  - Assets/UI/Styles/Shop.uss
  - Assets/UI/Styles/Social.uss
  - Assets/UI/Styles/Tokens.uss
  - Assets/UI/Styles/Workshop.uss
  - Assets/UI/Resources/Lobby/Workshop.uss
  - Assets/UI/UnityDefaultRuntimeTheme.tss
verified: 01aebc96
---

# UI art

## Purpose
One theme, icon set and component kit for lobby, draft and match UI. Missing art falls back to drawn or generated placeholders, so screens stay usable.

## Owns
- `Assets/UI/Styles/` shared and lobby sheets (match sheets belong to `match-ui`), `Fonts/`, the runtime theme, `UIArtTheme.asset`, the theme drawer.
- Top-level `Assets/UI/Scripts/` theme, icon and component files; `StagePaperArt`, `PaperRasterizer`, `StageArt` in `Lobby/Stage/`.
- Assembly-CSharp until stream C makes `NodeWar.UIArt`.

## Inputs
- `DistrictVisualTable` from `world-view`: district icons and stickers, referenced by the theme.
- Theme entries authored in the Inspector from `tooling` setup and drawer: kind and context pairs.
- Reduced motion and layout names from `lobby-ui`, `match-ui`: layouts keep the names and types listed in `UiRequiredNames`.

## Outputs
- `UIArt.Theme`, `UIArtTheme.TryIcon` to `match-ui`, `lobby-ui`: loaded once per play session from `Resources/UIArtTheme`; null theme means defaults.
- `LobbyIcon` (`Kind`, `Context`, `SetResourceTint`; UXML attributes) to `lobby-ui`, `match-ui`: always draws something; unknown kinds get a placeholder, `None` draws nothing.
- `ItemFamily`, `ItemTint` to `lobby-ui`: stable district grouping and eight-colour placeholder tint and monogram.
- Components `MkCard`, `MkPanel`, `MkSheet`, `MkPlayerRow`, `SegmentedSwitch`, `LobbyToggle`, `PaperCard`, `PaperButton`, settings rows, `LobbyMotion` to `lobby-ui`, `match-ui`: reduced motion supported.
- `UiRequired` to `lobby-ui`, `match-ui`: reports missing behaviour elements in editor and development builds without aborting binding.
- `Tokens.uss`, `Components.uss` to all UI Toolkit panels through `UnityDefaultRuntimeTheme.tss`.

## Files
- `UIArtTheme`, `UIArtLookup`, `UiArtMath`: theme asset, exact-then-Anywhere lookup, bounded gauge geometry.
- `LobbyIcon`, `LobbyIconKind`, `LobbyIconContext`, `LobbyIconUsage`, `InkPen`: icons, usage table for Inspector and runtime warnings.
- `Mk*`, `SegmentedSwitch*`, `LobbyToggle`, `LobbyMotion`, `LobbyElementMotion`, `Settings/`: component kit and motion.
- `PaperCard`, `PaperButton`, `PaperMath` (pure), `StagePaperArt`, `PaperRasterizer`: paper drawing and generated Workshop art.
- `Styles/`, `Resources/Lobby/`: sheets, Phosphor SVGs, paper grain.

## Invariants
- Never renumber or reuse serialized `LobbyIconKind` or `LobbyIconContext` values; value 11 is retired. Context zero is `Anywhere`.
- Lobby surfaces use bundled Phosphor SVGs tinted by USS, ahead of theme sprites; Shop and match use theme sprites, then drawn glyphs. First duplicate theme pair wins, even if empty.
- Layout-imported screen USS overrides theme rules regardless of specificity: shared tokens and `ui-` classes go in the theme.
- Lobby colour, type and edge overrides live in the `.lb-root` token block; `:root` stays the match and draft values, with Shop keeping its own type.
- Art never alters gameplay, picking or bindings; keep player ownership colours distinct from item tints.
- Gauge skinning is by `--res-*` and `--dial-*` USS properties.

## Status
- Done: theme lookup, icon set, component kit, settings controls, paper fallbacks. Theme icon entries are empty; gauge skins and Addressables are absent.
- Expected: stream C moves theme and icon types to `Assets/UI/Scripts/Art/` and adds `NodeWar.UIArt`.

## Pressure points
`UIArtTheme` references `DistrictVisualTable` in view code, which a reference-free `NodeWar.UIArt` cannot.
Generated paper textures cap at 512px; unknown IDs are uncached.
Visual contract is `docs/ui/panel-language.html`; build rules are the `game-ui` skill.

## Tests
`NodeWar.View.Tests`: icon usage, labels, context compatibility, drawer, lookup order, art maths, required names. `NodeWar.Lobby.Tests`: item family and tint, paper, motion, toggle maths. Tint, clipping, font weight, Inspector menus and device rendering need Unity.
