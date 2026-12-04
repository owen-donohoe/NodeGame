---
name: cs-review
description: Boundary, code-standard and post-review check to run on any significant C# diff before it merges. Use when reviewing an engineer's branch or your own diff.
---

# cs-review

Run this on a diff, not on the whole codebase. Read every changed file in full,
plus the cards of the modules it touches. Report each section as PASS, FAIL or N/A.
For each FAIL, give the file, the problem and a one-line fix.

## 1. Ownership and boundaries
- Every changed path is inside the brief's owned paths. The only allowed exception
  is `dotnet/*.csproj` link lines for moved files.
- Every `using` and asmdef reference is allowed by **Allowed references** in
  `docs/map.md`. Look for code that dodges an asmdef through Assembly-CSharp.
- Every interface a neighbour card lists as an Input or Output is unchanged, unless
  the brief changes it.
- Presentation (`Game/View`, `Game/UI`, `Assets/UI`, `Assets/Legacy`) never writes
  `SimulationState` and never calls `CommandProcessor` or `GameSimulation`. UI
  prices and eligibility call the simulation's own read-only helpers rather than
  restating the rule.
- Net holds no game rules. Backend keeps rating, inventory and settlement
  server-owned. `Backend/Shared` and other pure assemblies stay UnityEngine-free.

## 2. Code standard (`docs/roles/engineer.md`)
- **Fail hard.** Required collaborators are checked once, at construction, and
  the check throws. Flag every remaining `if (x != null)` around a required
  dependency, and every silent default.
- **Untrusted edges only.** Packets, Cloud payloads and player commands are
  validated and rejected deterministically. Nothing throws inside a tick.
- **Comments.** Flag comments that restate code, narrate history, or duplicate a
  card. Flag XML docs on internals.
- **Data structures.** Check:
  - arrays indexed by ID in the model;
  - no LINQ, closures or allocations in `Update` or tick paths;
  - no `Dictionary` or `HashSet` iteration in `Simulation/`;
  - total-order comparators.
- **Surface.** Nothing public that no card's Outputs lists.

## 3. Post-review: what should not be in the diff
- **Rewritten:** new code that duplicates an existing helper. Name the helper.
- **Duplicated:** the same logic twice within the diff, or alongside unchanged
  code.
- **Irrelevant:** code with no consumer, abstractions with one implementation and
  no test or replacement need, and speculative parameters.
- **Out of scope:** changes the brief did not ask for.

## 4. Unity
- `[SerializeField]` fields stay in their MonoBehaviour's file.
- Scene- or prefab-referenced classes keep their name, file and GUID. Moves use
  `git mv` with the `.meta` file.
- No `GetComponent` or `Find*` calls in `Update`. No `Awake` that depends on
  another object's `Awake` order.
- No field rename that breaks serialized data.

## 5. Simulation and wire (only if they changed)
- Run the `determinism-guard` skill.
- A new state field is in the hasher and `CopyFrom`.
- A new command has a `CommandProcessor` case and an `InputSerializer` change.
- Wire changes bump `ProtocolVersion`; rule changes bump `SimulationVersion`.

## Output
List the sections with their verdicts, then the required changes before merge,
then optional improvements.
