---
type: Executor Skill
title: Drive a connected Unity Editor from the CLI
description: How to check for a connected Editor, capture and inspect it, and avoid the known traps.
tags: [unity, cli, executor, editor]
generated: { by: claude-opus-5, at: 2026-09-13T00:00:00Z }
status: draft
---

# Drive a connected Unity Editor

First:

```bash
unity status
```

Only an instance in state `ready` counts. Anything else is normal: do not debug
it or make it a precondition. Fall back to [run-dotnet-tests](run-dotnet-tests.md)
and `scripts/compile-check.ps1`.

A connected Editor sees what compile-check cannot: scene and prefab wiring.
Change scenes and prefabs only through it, and only with instruction; never edit
the YAML by hand.

## Commands

`unity command` lists everything. Main ones:

| Command | Use |
|---|---|
| `capture_scene_view`, `capture_game_view` | PNG of the Editor |
| `console`, `console_status` | Console and compile failures |
| `run_tests`, `list_tests` | EditMode suite |
| `create_gameobject`, `add_component`, `attach_script` | Scene edits |
| `eval` | Arbitrary C# on this machine against live project state: use only for reads and requested changes |

With several Editors open, pass `--project-path <repo>` (else `AMBIGUOUS_EDITOR`;
the default follows the current directory).

## Capture traps

- `capture_game_view` defaults to the camera source, which misses Screen Space
  Overlay panels such as every `UIDocument`. Use `--source screen` (Play mode only).
- In Edit mode a runtime panel never lays out (`worldBound` is NaN, no
  `OnEnable`). Answer layout questions in Play mode.
- `--save_path` must be inside the project. Write to `Temp/shots/` and delete it
  with `AssetDatabase.DeleteAsset` before finishing.
- The Game view repaints only when drawing: repeat an empty capture once.

## `eval` traps

- Code compiles as a method body: no `using` directives, no extension methods
  (including `Q()`); walk visual trees by `childCount` or qualify fully.
- Default timeout is 5 s; use `--timeout 30` for heavy work. A timed-out call still
  ran, so repeating a mutation can apply it twice.

## Reaching a mid-match phase

`Gameplay.unity` skips the draft without a `MatchConnection`. Add a temporary
GameObject with one in Edit mode, `isBotMatch = true` and
`loadout = NodeWar.Lobby.LoadoutData.CreateEmpty()`.

- Reopening the scene discards it; add it again.
- A bot match is short and returns to the lobby: freeze it
  (`Time.timeScale = 0`) in the same `eval` that finds the phase.
- Delete the object and re-save the scene afterwards.

## Editor stops answering

Usually Safe Mode from a compile error. Confirm with `unity pipeline list`, fix the
error and restart Unity. Do not fall back to hand-editing assets.

## Requirements

The Unity CLI installed and signed in per machine (`unity auth status`), and
`com.unity.pipeline` in `Packages/manifest.json`. Both are beta. This file
declares no sources: its subject lives outside the repo.
