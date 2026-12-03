# Git hooks

Install once per clone:

```
git config core.hooksPath scripts/hooks
```

Check with `git config --get core.hooksPath`; remove with
`git config --unset core.hooksPath`. It replaces `.git/hooks/`.

| Hook | Check | Severity |
|---|---|---|
| `pre-commit` | `scripts/sim-guard.ps1` | Blocks, only for staged C# under `Assets/Scripts/Game/Simulation/` |
| `pre-commit` | `scripts/doc-budget.ps1` | Blocks, only for staged `docs/`, `CLAUDE.md` or `AGENTS.md` |
| `pre-commit` | `scripts/okf-stale.ps1` | Advisory: reports and lets the commit through |

Freshness is advisory because the reverify stamp names the code commit, so it
follows in its own commit. `git commit --no-verify` skips the hook. The guard is
only the mechanical part of the `determinism-guard` skill.
