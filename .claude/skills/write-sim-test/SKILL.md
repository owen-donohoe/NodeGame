---
name: write-sim-test
description: Add correctness and repeatability coverage for simulation behavior using existing fixtures, state/hash guards and sanctioned baselines.
---

# Write a simulation test

Follow `docs/contracts/determinism.md`, `docs/roles/engineer.md` and existing test
patterns. Inspect the relevant suite before writing code.

1. State the behavior, known inputs and independently expected integer outcome.
2. Build the smallest useful fixture:
   - Use `TestBoardFactory` for isolated rules, with terrain and board hash 0.
     Complete recorded matches use `MatchFactory.Build`; choose
     `BoardFixtures.LandGrid`/`LandGrid3x3` for incidental geometry or
     `PremadeMaps.Hourglass01` for terrain/Pier legality. Resolve IDs with
     `MatchFactory.CellToNode`, never assume rectangular node numbering.
   - Install balance on both `GameSimulation` and `CommandProcessor`.
     `MatchFactory.Configure` also installs path settings; Build alone does not.
     Static configuration forbids parallel fixtures/matches in one process.
   - Give runs independent mutable arrays and explicit era tables/stats. Missing
     player entries and balance lookups fall back to era 0.
   - Set neutral state deliberately: `nextBreacherID=-1`; breach/respawn/recruit,
     bank/collection/health and off-leg duration fields zero; toggles false.
     Fill district health when testing an active passive effect. Supply positive
     validated tuning; missing tuning cannot enable free recruit/forge actions.
     Default balance enables tempo, caps and breach channel; disable explicitly
     when isolating the disabled-channel rules.
3. Apply real `GameCommand`s in explicit order, explaining non-obvious choices.
   Advance only the ticks needed to reach the witness condition.
4. Assert exact fields and refusal hash equality, one logical outcome per
   assertion. Select relevant edge cases from the contract:
   - Tempo stage boundary, sub-100 integration and remainder; resource-cap
     wasted completions/Forge refusal and cap-zero behavior.
   - Breach arrival/completion/resume, no threshold-drop-only loss and
     simultaneous cancellation. Sticky targets survive interruptions; fighting
     commands preserve attack clocks; resumed work starts next tick.
   - Tick-start claiming/frontier/healthy Fortress snapshots; lowest-ID workers
     and highest non-stacking aura; health drains before bar, regenerates only
     at full owner bar, resets on ownership changes, and zero max is healthy.
   - Banks alternate healthy Storehouse output, pause full, carry overshoot,
     preserve neutral stock and pay once on capture. Collection has independent
     non-tempo dwell, cap-skipping resource priority, locks, cancellation and
     ownership reset. Use `BankRules` for shared lock/collector/status semantics.
   - Minions pay Workshop cost/cooldown/cap, move and collect but never
     claim/work/breach/equip/respawn or damage; combat targets them and death
     consumes them. Economic enemy checks use `IsBody`.
   - Piers share gate refusal and previous-node retreat, preserve sticky
     targets, use departure-latched ceiling travel and covered-distance reversal.
     Cover ownership changes, route/gate costs, speed-dependent paths and ID ties.
   - Town pays each player once, consuming entitlement before cap checks.
     Recruitment tests pre-increment costs, persistent counts, cooldowns,
     dead-inclusive caps, overflow/refusal, absolute toggles and ascending-node
     auto-recruit after production; ownership loss resets only node fields.
5. Add a `_Determinism` test: reconstruct the same scenario twice, run identical
   inputs and compare `SimulationStateHasher` results. This proves repeatability
   within a build, not compatibility with another build. New state also needs
   hash/`CopyFrom` coverage; reflection guards reject missing/aliased copies.
   Balance fields belong in `BalanceHasher`, board identity in `BoardHasher`.
6. For lossy-link/rollback/replay integration use `dotnet/CoreRulesFixture`
   (`hourglass-01-acceptance`) or `dotnet/BankRulesFixture`
   (`hourglass-01-banks-acceptance`). Keep test maps distinct from shipped IDs;
   assert witnesses that each intended rule fired. Bank fixture includes the
   Warrior stats needed for Equip; default tuning has no suit stats.
7. Preserve baseline version **6**, hashes **2084609368** and **-1780012649**.
   Never re-pin to turn a failure green. Any authorized change follows
   `docs/computations/determinism-baseline.md` with coordinated simulation/pin
   version changes; conditional neutral hashing does not excuse behavior drift.
8. Run `dotnet test dotnet/NodeWar.sln`; if absent from PATH use
   `& 'C:\Program Files\dotnet\dotnet.exe' test dotnet/NodeWar.sln`.
   For receipts follow `docs/skills/run-dotnet-tests.md`: NUnit logger goes to
   the simulation project only. Use `scripts/run-tests.ps1` for Unity batch
   verification with the Editor closed. Headless checks do not see scene wiring.

Produce correctness and determinism methods in the existing assembly/namespace.
Report checks and any missing state/hash/copy registration.
