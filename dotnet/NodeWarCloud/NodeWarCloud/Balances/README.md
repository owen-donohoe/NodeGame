# Server balances

Run **Tools > Node War > Backend > Export Balance For Server** in Unity. Commit
`<signed-content-hash>.json` here before deploying Cloud Code. The export reads
`GameBalance.LoadShared()`; `GameBalanceData.Default()` supplies test tuning.

JSON files are embedded at build time. Rebuild/redeploy after adding an export;
retain balances needed by supported simulation versions. Exporting an existing
hash replaces only that file. `BalanceCatalog` checks each filename against its
computed hash. Referee verification refuses missing content with `unknown balance`.

See `docs/systems/cloud.md` for deployment boundaries and
`docs/contracts/determinism.md` for build identity rules.
