---
type: Guide
title: UI style guide
description: Node War menu layout, paper-and-ink material, stage and motion; panel-language.html is the visual contract.
tags: [ui, style, lobby]
status: stable
---

# UI style guide

The visual contract is `docs/ui/panel-language.html`. Use
`.claude/skills/game-ui/SKILL.md` for build checks and the `lobby-ui`, `match-ui`
and `ui-art` cards for interfaces. Tokens/components live in `Assets/UI/Styles/`.

## Layout

- Portrait, one-handed; primary actions in the bottom third; respect safe areas.
  Touch targets are at least 44 by 44 with 8 between neighbours; prefer 48.
- Currency strip above player strip: Coins/Laurels with add actions, then avatar,
  Name#TAG, era/RR and menu/notifications. Guild uses its own strip.
- Bottom tabs: Shop, Loadout, Home, Social, Guild. Selected tab is flat gold with
  ink outline, larger icon and label; other tabs show icons. Red dots mark news.
- Home centres the 3D stage; mode/primary play and next-crate progress sit toward
  the bottom, with crates beside the play action.
- Bottom sheets support contextual browsing/editing; centred panels confirm
  actions. Searching, crate opening, report and guild chat use full screens.

## Paper and ink

- Parchment fill, 2 px outline and thick bottom edge as the only shadow. Use the
  contract's outer/inner/light edge tokens and one outline level; inside panels,
  only pressables carry outlines. Lists are ledgers with flat, divided rows.
- Warm paper/earth palette, ink text, muted greens and gold primary action;
  urgent red is reserved for urgent marks/actions. Pages use meaning tokens,
  never raw colours or palette tokens.
- Phosphor Bold icons: ink on paper, paper on dark buttons.
- Lobby display text uses Lilita One; body/meta uses Fredoka SemiBold, with
  0.04 em tracking. Titles 34, headings 17-24, names 15-17, body 15-16, meta at
  least 13. Keep Shop's Kalam typography/look; it is outside the panel contract.
- Main actions press down by collapsing their bottom edge. Avoid blur, glass,
  extra shadows and nested outlined containers.

## Stage and motion

Paper cut-out district/unit sprites stand in a 3D world with baked ink outlines;
the ocean marks unplaceable space. Stage materials come from one factory.

Motion is short and physical: slide, drop and settle over roughly 150-350 ms,
with slight press squash. Reserve glows/fades from nothing for rewards. Follow existing reduced-motion behavior. World remains
visible between panels; modal scrims are 25%. Verify actual Unity screenshots,
safe areas and text overflow; headless tests cannot establish visual quality.
