---
description: Reconcile Notion Roadmap Now/Done with git and report documentation freshness.
---

# Update

Notion Roadmap holds Future (plans), Now (work with commits landing) and Done
(shipped milestones). Preserve Future plans and user-authored content.

- Node page: `3cde745f-f2df-8139-8e3d-e93fac741de0`; its first line is
  `Last update: <sha>`.
- Roadmap source: `collection://9aa1895c-262d-4843-80a0-6bda9d3fcfbd`.
- Properties: Item, Status (Future/Now/Done), Area, Release, Systems, Order, Shipped.
- Read `notion-query-data-sources` in view mode with Default view
  `view://d9127d3c-a1b0-445c-be79-e892b8d39580`; filter returned rows locally.
  Avoid quota-limited SQL mode.

## Read

1. Read the Node page's update SHA and Roadmap Now rows.
2. Read merged PR titles with
   `gh pr list --state merged --search "merged:>=<date of that sha>"`
   and subjects with `git log --oneline <sha>..origin/main`.
3. Read unmerged branches with `git branch -a --no-merged main`.
4. Stop when sufficient. Open files/diffs only for a specific ambiguous row,
   starting with `git show --stat`.

## Reconcile

- Completed Now row: mark Done, fill Shipped as `#<pr> (<date>)`, preserve body.
- Merged work without a row: create Done with PR title, Area, Systems and Shipped;
  group PRs belonging to one milestone.
- Recent unmerged work without a Now row: create Now or move a matching Future
  row to Now without rewriting its plan.
- Now without commits for two weeks: report; do not move it.
- Set the Node page's update SHA to `origin/main` head.

Never delete rows or alter user-authored changes without asking.

## Report

Run `powershell -File scripts/okf-stale.ps1` and
`powershell -File scripts/doc-budget.ps1`; include their flags. Report what moved
and what needs the user; say explicitly when nothing needs the user.
