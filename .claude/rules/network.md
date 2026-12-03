---
paths:
  - "Assets/Scripts/Game/Network/**"
---

# Network rules

Load `netcode` through `scripts/context.ps1`; follow
`docs/contracts/determinism.md` and `docs/roles/engineer.md`.

- Transport commands/hashes, setup/draft, heartbeats and emotes; gameplay rules
  and balance stay in simulation/configuration.
- Tick drivers apply agreed inputs. `LockstepCore` may restore a
  simulation-produced confirmed snapshot with `CopyFrom` for rollback; it cannot
  invent gameplay decisions.
- Keep the pure lockstep core free of UnityEngine. Pass clocks and logging sinks
  in; Unity/platform work belongs in adapters.
- Pair command/serializer changes in one commit. Wire incompatibility bumps
  `ProtocolVersion.Current`; command-layout changes also require a fresh TICKS
  tag. Known log tags never change meaning. See `commands` and `match-log`.
- `CommandsApplied`/`HashComputed` are observation/recording events; subscribers
  never change simulation results.
