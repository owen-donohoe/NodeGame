---
paths:
  - "Assets/Scripts/Game/Simulation/**"
---

# Simulation rules

Follow the boundary in `CLAUDE.md` and the full
`docs/contracts/determinism.md`; use the `simulation`, `commands`, `board` and
`economy` cards for ownership and interfaces.

- Iterate arrays/lists in canonical order. Dictionary/HashSet enumeration cannot
  decide results; network-local bookkeeping is outside simulation state.
- Derive seeds only from replicated state, never clocks or machine-local data.
- `MatchFactory` constructs recorded tick-zero states for live play, referee and
  headless runs; minimal unit fixtures do not replace that path.
- Suit/district tuning belongs on the corresponding per-era stats entry.
- Apply `docs/roles/engineer.md`: plan simulation work, reject untrusted commands
  deterministically, register state in both hashing and copying, and run the
  required checks. Review `.claude/skills/determinism-guard/SKILL.md` for checks
  the mechanical `scripts/sim-guard.ps1` cannot establish.
