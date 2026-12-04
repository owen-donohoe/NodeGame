---
system: example
summary: One line, at most 140 characters. What this module is for.
sources:
  - Assets/Scripts/Example/
verified: 0000000
---
<!-- Copy to <system>.md. Budget: 700 words for the body (scripts/doc-budget.ps1).
     Keep these headings in this order; write "None." under an empty one. Present
     tense. No dates, PR numbers, line numbers or history. Name a neighbour by its
     card name in backticks so scripts/context.ps1 can route to it. -->

# Example

## Purpose
One or two lines: what this module does and what breaks without it.

## Owns
- Paths this module owns, and its assembly (or "Assembly-CSharp until <stream>").

## Inputs
- `Type` from `producer-card`: what arrives, and the precondition this module may
  assume. A violated precondition is a bug in the producer: throw, do not repair.

## Outputs
- `Type` to `consumer-card`: what leaves, and what this module guarantees about it.

## Files
- `File.cs`: responsibility, one line. List every file another module touches;
  group internal files by folder.

## Invariants
- Rules a change could break. One line each.

## Status
- Done: what exists and works now.
- Expected: the next change, naming its wave from **Planned waves** in `docs/map.md`.

## Pressure points
At most three lines: known debt or limits a planner must see.

## Tests
Which projects or suites guard this module, and what they cannot see.
