# WS01 validation checkpoint

Validated November 19, 2026, on branch `codex/pulseping-1.0.5-ws01`, based on
`08d8815dc7a0453492e169d5332be4e0d5ccfdf4`. No production changes or version increment.

| Check | Observed result |
| --- | --- |
| SDK using existing local shell helper | 10.0.404 x64; root global.json resolved |
| Restore and Release compile | PASS; zero compiler warnings and errors |
| Original updater suite | PASS; 7 output groups, 10 explicit scenario checks; unchanged source |
| New default suite | 13 PASS, 0 FAIL, 0 SKIP; exit 0 |
| Separate known-defect suite | 0 PASS, 8 FAIL, 0 SKIP; exit 1 |
| Wrapper error propagation | `Test-Baseline.ps1 -KnownDefects` returns a terminating failure, not success |
| Original standalone build script | PASS; previous outputs preserved before invocation |
| Executable | 1.0.4.0; AMD64 (PE 0x8664); unsigned; 116291726 bytes |
| Production/workflow/original test diff | Empty against baseline main |

Standalone SHA-256:
`D153C5F565C445A149F80E554D37274D5AFF271C3ED2C10D755C18C64B860FB0`.
It matched the prior local Milestone 1 artifact on this SDK.

Known-defect evidence (these are **failed repaired-behavior assertions**):

| Test | Actual result |
| --- | --- |
| D01 pause | Paused card becomes Online, attempts=1, history=[123] |
| D02 clear | Empty target becomes Online, attempts=1, history=[123] |
| D03 replacement | New target receives old target's 123ms sample |
| D04 detached export | Expected 2 hosts, exported 1 |
| D05 detached theme | Card retained Light when Dark applied |
| D06 import overflow | Input 65, imported 64, warnings 0 |
| D07 invalid entry `[null]` | Original populated cards replaced by two blank cards, errors 0 |
| D08 dashboard | At 1180x600 client size, 58 of 64 cards clipped, AutoScroll=false |

No fake installer implementation or source-text assertion is counted as runtime
rollback coverage. Restart-health/crash recovery remains NOT RUN. Same-host
reordering after invalidation needs a production transport/session seam; current
coverage verifies serialization and independent-host reverse completion order.
Native UI behavior and performance were not retested in this headless workstream.

Detailed local command output is retained under ignored `artifacts/ws01/`:
`restore.log`, `build.log`, `validation.log`, `known-defects.log`, `publish.log`,
and `executable.json`. The retained previous executable/publish tree is in a
uniquely named `preserved-baseline-*` directory there. Milestone 1 evidence stays
in `artifacts/milestone1/`. Neither local paths nor generated files enter the commit.

See [development commands](development.md) and [future workstream contracts](v1.0.5-plan.md).
The SDK policy is compatible by configuration with Actions' stable 10.0.x setup;
no remote CI run, workflow edit, push, release or deployment was performed.
