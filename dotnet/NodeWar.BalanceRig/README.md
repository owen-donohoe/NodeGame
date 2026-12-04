# NodeWar.BalanceRig

Headless bot-vs-bot matches over the shipped simulation. It changes no
simulation or balance behaviour.

```powershell
$env:PATH = 'C:\Program Files\dotnet;' + $env:PATH
dotnet run --project dotnet/NodeWar.BalanceRig -- --matches 100 --seed 1 --cap 6000 --out out/rig.csv
```

Options: `--matches N`, `--seed S`, `--cap TICKS`, `--out path.csv`,
`--loadout Barracks,...|none`, `--delay TICKS`, `--swap-seats on|off`,
`--v2-overlay`, `--balance file.json`, `--board file.asset`, `--trace SEED`.
The default board is the shipped catalog map; a `--board` file without terrain is
refused.

## Seeds and seats

`--matches N` is N seeds. With `--swap-seats on` (default) each seed plays twice
from one draft, as drawn then mirrored with the players' setups swapped: 2N rows
sharing `pair_id`. Mirroring follows the map's declared symmetry; an explicit
`--board` file gets a half turn. Paired outcomes need not match, because ID
tie-breaks can favour a seat.

## Balance hashes

A balance export's filename must equal its hash. The run prints the *source* hash
and the *effective* one (after `--v2-overlay`); only the effective balance plays.

## Output

For `--out name.csv`:

| File | One row per | Holds |
|---|---|---|
| `name.csv` | match | match columns, then timeline summary |
| `name.windows.csv` | match and 10 s window | commands, idle samples, idle villager-ticks and peak, by player |
| `name.flips.csv` | complete owner change | tick, node, core flag, from/to, claim or neutralisation, recapture |

Rows carry `schema` and `map` (`<cols>x<rows>-n<nodes>-<board hash>`). Windows are
keyed by the tick a command was applied on; the last is partial.

- **Commands**: records applied, refused ones included.
- **Idle**: living, unconsumed villagers in state `Idle`.
- **Flips**: complete owner changes. **Recapture**: a claim by someone other than
  the last non-neutral owner.
- **Opening contested**: first `CombatStarted` at a non-core node in post-ticks 1..600.
- **Lead at 1200**: P0 minus P1 non-core districts on post-tick 1200.
- **Snowball**: whether that leader won. Ties, capped matches and matches ending
  before 1200 are excluded, each printed with the eligible denominator (`n/a` if
  none).
