---
type: Executor Skill
title: Run the EditMode test suite
description: The two Unity runners for Assets/Tests/EditMode/, when each applies, and the receipt they write.
tags: [testing, executor, unity, receipt]
generated: { by: claude-opus-5, at: 2026-08-31T00:00:00Z }
verified:
  - { by: claude-sonnet-5-5, at: 2026-12-03T00:00:00Z }
verified_at_commit: 01aebc96
status: stable
sources:
  - id: batch-runner
    resource: scripts/run-tests.ps1
    title: Batch-mode EditMode runner
  - id: live-runner
    resource: scripts/run-tests-live.ps1
    title: Live-Editor EditMode runner
  - id: bridge
    resource: Assets/Scripts/Editor/TestBridge.cs
    title: TestBridge trigger/done handshake
---

# Run the EditMode test suite

Use these when the question is whether code works in Unity. For pass/fail and
receipts without an Editor, prefer [run-dotnet-tests](run-dotnet-tests.md).

| | `scripts/run-tests.ps1` | `scripts/run-tests-live.ps1` |
|---|---|---|
| Editor must be | Closed (one process locks the project) | Open and compiled cleanly |
| How | Unity `-batchmode` | Drives the open Editor |
| Timeout | None | 300 s waiting for the Editor |
| Stale-code risk | No | Yes |

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run-tests.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\run-tests-live.ps1
```

Keep `-ExecutionPolicy Bypass`: Windows may refuse to load the script without it.

## Live runner

The script writes a GUID to `TestResults/trigger.txt`. `TestBridge` waits until
the Editor is idle, runs the suite, writes `results.xml`, then writes the same
GUID to `done.txt`; the script accepts only its own GUID.

**It can pass against stale assemblies.** Unity recompiles changed files when it
gains focus, so after editing, focus the Editor and let it finish compiling
before triggering. A green live run is feedback, not proof; for a receipt to rely
on, use batch mode or `dotnet test`.

A timeout (exit 2) means the Editor is closed, still compiling, or `TestBridge`
failed to compile.

## Receipt and exit codes

Both write NUnit3 XML to `TestResults/results.xml`. Pass/fail comes from the XML,
since Unity's exit code only says the run completed. The determinism verdict is
`docs/attesters/hash_baseline.ps1`
([determinism-baseline](../computations/determinism-baseline.md)); it rejects a
receipt older than the watched sources but cannot tell which assemblies ran.

| Code | Meaning |
|---|---|
| 0 | Run completed, all tests passed |
| 1 | A test failed, or `results.xml` missing or malformed |
| 2 | Live runner only: timed out waiting for the Editor |
