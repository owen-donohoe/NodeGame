---
paths:
  - "Assets/Scripts/Game/View/**"
  - "Assets/Scripts/Game/UI/**"
  - "Assets/UI/**"
  - "Assets/Legacy/**"
---

# View / UI rules

Load the relevant `world-view`, `match-ui`, `lobby-ui` and `ui-art` cards.
Follow `docs/roles/engineer.md`; scene values select the active presentation tree.
For lobby styling use `docs/ui/panel-language.html` and the `game-ui` skill.

- Read simulation state; affect gameplay only by enqueueing `GameCommand` through
  the command sink/InputBuffer. Never call `GameSimulation`/`CommandProcessor`
  or write state. Stamp `issuedOnTick` from the state tick count.
- Floats, frame clocks and interpolation are presentation-only tools.
- Draft precedes `SimulationState`. Read the supplied `DraftState`; submit through
  `ConfirmLocalPlacement` (the draft interaction port after wave 0 wiring).
  Clear local pending state before submitting, since placement can be refused.
- `TryGetPendingPlacement` describes the displayed placement; timeout rules stay
  in draft orchestration. Implement `IDraftPresenter` without assuming which
  stack the composition root selects.
