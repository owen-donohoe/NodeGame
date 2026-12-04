---
name: determinism-guard
description: Review simulation changes for deterministic ordering, state coverage, command formats and presentation boundaries beyond sim-guard.ps1.
---

# Determinism guard

Read the diff and `docs/contracts/determinism.md`. Use the `simulation`,
`commands`, `board` and `economy` cards for interfaces. Run the mechanical
`scripts/sim-guard.ps1` alongside this review; it cannot prove these properties.

## Checklist

1. **Boundary:** no UnityEngine types/references in simulation; no View/UI reads
   or calls. Presentation submits commands, never mutates state or invokes rules.
2. **Arithmetic:** integer-only logic, scaled fractions and safe `long`
   intermediates. Tempo uses inclusive cumulative integration and consecutive
   differences, accepts positive sub-100 percentages and carries production
   overshoot. Validate schedules and overflow limits. Positive resource caps
   clamp starts/gains; nonpositive means uncapped. Forge spends no materials at
   metal capacity; full banks pause production.
3. **Time/randomness:** no wall/frame clock or machine-local seeds. Derive seeds
   from replicated state; draft fallback transmits a legal chosen placement.
   Any stored match RNG belongs to `SimulationState`, is hashed/copied and
   advances only within `SimulateTick`.
4. **Collections/sorts:** no Dictionary/HashSet iteration deciding results; every
   sort has a total order ending in ID. No nondeterministic LINQ ordering.
5. **Tick order:** preserve tick-start owner/healthy Fortress snapshots,
   movement, combat, breach then claiming, workers/Storehouse/collection/
   auto-recruit, healing, respawns, win-check, order-resume and final derived
   breacher refresh. Ascending IDs settle worker/recruit/aura ties; resume has
   no same-tick contribution.
6. **Rule interactions:** review changed behavior against the contract, especially:
   - claim health drain before bar, full-health passive effects and ownership
     resets; Fortress highest aura, lowest-source tie, resistance floor and
     invalid-array refusal;
   - banks' locks, non-tempo dwell, cap pauses, stock preservation on
     neutralisation and single capture payout;
   - Minion body exclusions, targetability, no damage/equip/respawn and consumed
     death; Town entitlement spent before cap checks; shared recruit mutation;
   - shared Pier gate/retreat rule, physical routing costs and departure-latched
     leg time; breach-this-tick loss, simultaneous cancellation and disabled
     channel behavior.
7. **State/hash/copy:** every added/removed mutable field reaches both
   `SimulationStateHasher` and `CopyFrom`; nested mutable arrays never alias.
   Preserve explicit neutral defaults/tags/indexes (`nextBreacherID` is -1).
   Keep persisted enum numbers stable and `Breaching` after `Dead`. Reflection
   guards must cover state, bank/health and balance additions.
8. **Identity/configuration:** board additions reach `BoardHasher` and a compatible
   log chunk; balance additions reach `BalanceHasher`. Per-type tuning stays
   per-era. All recorded starting states use `MatchFactory`, shared placement
   legality and fail-hard board validation. Configure process-global statics
   before use; serialize matches/fixtures in a process.
9. **Commands/formats:** add processor case, `CommandTypes.IsKnown`, serializer
   and log acceptance together, with unknown-type refusal and round-trip tests.
   Validate before spending. Wire incompatibility bumps `ProtocolVersion`;
   `GameCommand` layout changes require a new TICKS tag. Preserve six-int payload
   semantics unless explicitly versioning. Setup agreement precedes draft;
   catalog identity is checked by guest and referee.
10. **Versions/verification:** changed same-input behavior or result-affecting
    state bumps `SimulationVersion` even with conditional hashing. Current
    version and `BaselinesPinnedAtSimVersion` are **6**; pins are **2084609368**
    and **-1780012649**. Never re-pin to hide cross-platform divergence. Follow
    `docs/computations/determinism-baseline.md` for an authorized baseline change.
    Run relevant correctness/hash/copy tests and `dotnet test dotnet/NodeWar.sln`.
    A two-peer run beyond a checkpoint establishes exchanged-hash agreement;
    local tests do not verify scene/prefab wiring.

## Report

Mark every numbered item PASS, FAIL or N/A. For FAIL give file, location and exact
problem; for N/A explain briefly. End with overall PASS/FAIL and required fixes.
Report findings without speculative inline fixes.
