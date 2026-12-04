# NodeWarCloud.Tests

Run with `dotnet test dotnet/NodeWarCloud.Tests` (or the whole solution).

## Catalog validation

The tests validate the embedded catalog, its enum-derived IDs, and the working
JSON against the catalog at `git show HEAD`. Keep old IDs and identity fields:
retire entries, never delete or rename them. They need Git history; a missing
baseline fails.

Validate a candidate export before replacing the file (PowerShell):

```powershell
$env:NODEWAR_CATALOG_CANDIDATE = 'C:\path\candidate.json'
dotnet test dotnet/NodeWarCloud.Tests --filter FullyQualifiedName~CandidateCatalog_PassesAuthoritativeValidationAgainstCommittedFile
Remove-Item Env:NODEWAR_CATALOG_CANDIDATE
```

Set `NODEWAR_CATALOG_BASELINE_REF` to compare against another commit or branch
that contains the catalog.

## Producing an export

In the Editor: select a `CatalogDefinition`, run **Tools > Node War > Backend >
Generate Catalog** (adds only missing IDs), then **Export Catalog For Server**.
These tests are authoritative over the export's own checks.
