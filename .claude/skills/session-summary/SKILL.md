---
name: session-summary
description: Review the working diff and verification before committing a finished piece of work or wrapping up a session.
---

# Session summary

Follow `docs/roles/engineer.md` for scope, code review and reporting.

1. Read `git diff` and account for every changed file against the session goal.
2. Summarize implementation and deliberate omissions with their reasons.
3. List checks run, pass/fail results and any added tests. State unchecked wiring.
4. Identify incomplete work and the next logical step. Name possible Roadmap
   work for the user to decide; do not create it here. Work is tracked in Notion.
5. Check `scripts/okf-stale.ps1`: re-read affected cards against the source diff,
   correct drift and stamp the code commit in a follow-up documentation commit
   before calling the work done.
6. Suggest a conventional commit: `type: description`, present tense, under
   72 characters, normally without scope parentheses. Use fix, feat, refactor,
   test, docs, chore, build or ci; add a short body explaining what and why.

Report in this order, at most five lines each:
**CHANGES | TESTS | REMAINING | COMMIT MESSAGE | NEXT STEP**.
NEXT STEP is one sentence; end there.
