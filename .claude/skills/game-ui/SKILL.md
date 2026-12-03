---
name: game-ui
description: Build/restyle Node War lobby UI Toolkit screens using the panel visual contract, readable type, shared containers and explicit overflow rules.
---

# Game UI craft

Read `docs/ui/panel-language.html` before styling; it is the visual contract.
Use `.claude/plans/lobby-ui-spec.md` for layout, `docs/style-guide.md` for overall
style and the `lobby-ui`/`ui-art` cards for ownership and shared components.

For USS/UXML mechanics consult the installed Unity UI Toolkit skill at
`C:\Users\owend\.claude\plugins\cache\claude-plugins-official\unity\0.1.6-beta\skills\ui-uitk\`:
read `references/uss-guide.md` and `references/common-issues.md`, plus
`painter2d.md`/`custom-elements.md` when applicable. USS is not web CSS: use flex,
margins, percentages and children instead of grid, calc, box-shadow, nth-child
or unsupported gap. Prefer a class per concern over cancelling descendant rules.

## Panel language

- Parchment fill, 2 px outline, bottom edge 7 for panels and 5-6 for buttons/rows/
  tiles; press collapses the edge. Subtle paper grain, no blur/glass. Corners:
  panels 14, fields 12, buttons/avatars 8-10.
- Edge tokens: outer `#2d2319` against world, inner `#4d3d2d` inside panels,
  light `#c3aa85` only for a lip in shade. No other edge colours.
- One outline level: panel interiors are flat, sunk or hairline-divided; only
  pressables have inner-colour outlines. Pill navigation is flat gold when
  selected, without a lip. Page titles stamp directly on the world with an ink
  outline and no backing panel.
- Lists are one ledger: darker heading strip with trailing metadata, flat 56 px
  rows, 40 px avatar, name/meta and trailing action; hairline dividers.
- Switch outer box carries outline/lip; shaded track has none; lighter selected
  face has light lip and 4 px inset. Place switches inside the filtered panel.
- Keep world visible, no full-screen page backdrops; scrims 25%.
- Live TV uses 48 px player cards, 12 px RR and 6 px outer player-colour edge,
  with a taller 46 by 58 red VS. This contract-specific RR size is an exception
  to the general meta minimum.
- Item sheet: variant dots in preview, 52 px skin tiles, full-width ten-cell stats.
- Phosphor Bold icons only; tint ink on paper/paper on dark buttons with
  `-unity-background-image-tint-color`. Leave Shop's separate look intact.

## Readability and spacing

- Lilita One for display; Fredoka SemiBold for body/meta; 0.04 em tracking
  (about 0.6 px at 15 px). Avoid Patrick Hand/Kalam outside Shop and artificial
  weight outlines. Titles 34, headings 17-24, names 15-17, body 15-16, meta at
  least 13, BATTLE 32; line height at least 1.2 times size.
- UI Toolkit text measurement omits tracking: let labels grow or use
  `TrackedText.Track`/`SetText` so the final glyph survives.
- Paper text uses full ink; muted text is at least 70% ink. Body text needs a
  surface; world-stamped titles use the contract's display treatment.
- Single-line names/handles/guilds/offers use nowrap, hidden overflow and
  ellipsis. Long content cannot resize a fixed screen.
- Layout spacing: 4/8/12/16/24/32; card padding 12-16, card gaps 12, row gaps 8,
  side margins 12. Align shared edges and padding. Component dimensions above
  are explicit exceptions to spacing increments.
- Touch targets at least 44 by 44, preferably 48, with 8 separation. One gold
  primary action in the bottom third; secondary `mk-btn`, tertiary chips/text.
  Destructive actions use urgent red and confirmation.

## Containers and overflow

- `MkPanel`: centred width 340, max-height 80%, close button, Back/scrim close;
  use for Settings/Menu, notifications, mode/multiplayer pickers and every
  purchase/claim confirmation.
- `MkSheet`: bottom anchored with handle/drag dismissal for items, players,
  guilds and filters. Never stack sheets; panels may cover sheets.
- Full screens: Searching, Crate, Report, Guild chat. Only lists scroll; fixed
  headers/short panels/Searching fit content and clamp height.
- ScrollViews use Elastic touch, hidden scrollers and bottom padding equal to
  pill-nav height plus 12. Overlapping header clip edges sit at header midpoint.

## Verify

Review changed USS against these rules. Report per-screen text sizes, outline
widths and spacing; explain contract-specific exceptions. The lead captures
540 by 1200 screenshots: describe visible changes precisely for review. Verify
safe areas, overflow, touch/reduced-motion behavior and active scene wiring.
