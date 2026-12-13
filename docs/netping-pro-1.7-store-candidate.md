# Netping Pro 1.7 Store candidate — 1 December 2026

## Current static-dashboard revision

The startup toolbar and monitor actions use smaller buttons. Empty panes no longer render a topology illustration. Dashboard response rows update without animation. Traceroute retains its animation. All 74 regression checks and MakeAppx validation passed. The unpacked preview opened on Windows. The WACK result in the next section applies to the earlier Add Host package.

- [Current MSIX](../artifacts/store/91b3748e92814967919b642fb511a7f7/NetPing_1.7.0.0_x64.msix)
- SHA-256: 898638CD5EA48ED890551A049A6CA92F96E350F392B677DCF83B1071F6C7F2B6
- [Regression log](../artifacts/pro-1.7-static-dashboard-regression.log)
- [Packaging log](../artifacts/pro-1.7-static-dashboard-msix.log)

## Earlier compact-grid revision

Adding a third or fourth monitor reflows the startup window into two fully visible rows. Compact panes retain host controls and display status and summary metrics for active targets. Additional rows scroll inside the fixed window. Verified in the exact Windows preview with four panes and a live loopback monitor. All 74 regression checks and MakeAppx validation passed.

WACK 10.0.26100.9457 completed on this exact MSIX with overall **PASS** and PARTIAL_RUN=FALSE. It recorded 23 passes and one failure in the optional **Blocked executables** check. Microsoft treats optional Desktop Bridge checks as informational. [Raw WACK report](../artifacts/pro-1.7-compact-grid-wack.xml) · [Microsoft Desktop Bridge test guidance](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-desktop-bridge-app-tests)

- [Current MSIX](../artifacts/store/b9a13f5aa4ba4b1b8302c5314fdf337e/NetPing_1.7.0.0_x64.msix)
- SHA-256: 7816AEE03E4C7D10DC21B8F75A16200062389FED2529F5B50B0F82C8653B0FD7
- [Regression log](../artifacts/pro-1.7-compact-grid-regression.log)
- [Store-channel validation](../artifacts/pro-1.7-compact-grid-store-checks.log) · 17/17 passed
- [Packaging log](../artifacts/pro-1.7-compact-grid-msix.log)
- [Package identity and SHA-256](../artifacts/store/b9a13f5aa4ba4b1b8302c5314fdf337e/package-evidence.json)
- [Source file hashes](../artifacts/pro-1.7-compact-grid-source-files.csv)
- [Store listing and release notes](../packaging/Store/listing-draft.md)

## Earlier centered-footer revision

This candidate starts in a 760 × 352 logical-pixel landscape client area. Each monitor's address field and action buttons share a centerline with equal edge insets. The exact unpacked binary was visually checked on Windows. All 74 regression checks and MakeAppx package validation passed.

WACK 10.0.26100.9457 completed on this exact MSIX with overall **PASS** and PARTIAL_RUN=FALSE. It recorded 23 passed checks and one failure in the optional **Blocked executables** check. Microsoft treats optional Desktop Bridge tests as informational for Store onboarding. [Raw WACK report](../artifacts/pro-1.7-centered-footer-wack.xml) · [Microsoft Desktop Bridge test guidance](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-desktop-bridge-app-tests)

- [Current Store package](../artifacts/store/bc24229a417a4ddebe06b35c41eaa1d8/NetPing_1.7.0.0_x64.msix)
- SHA-256: 924A561F9B17510BE83D0873EE4439889A8C985A255F48E038EBDB72A568F580
- [Regression log](../artifacts/pro-1.7-centered-footer-regression.log)
- [Packaging log](../artifacts/pro-1.7-centered-footer-msix.log)
- [Package identity and SHA-256](../artifacts/store/bc24229a417a4ddebe06b35c41eaa1d8/package-evidence.json)
- [Source file hashes](../artifacts/pro-1.7-centered-footer-source-files.csv)
- [Store listing draft and release notes](../packaging/Store/listing-draft.md)

The linked public policy still uses the former PulsePing name and does not describe optional SMTP delivery. The revised policy is prepared locally for publication. Confirm the earlier 1.6 submission status and validate an installed upgrade before approving 1.7 submission. [Public privacy policy](https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md) · [Local revision](../PRIVACY.md) · [Microsoft Store readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)

## Earlier bezel-free revision

The bezel-free candidate supersedes the original MSIX recorded below. Monitors now fill the dashboard and share thin internal dividers. This revision passed all 74 regression checks and MakeAppx pack and unpack validation. Windows visual checks covered the split dashboard, a detached monitor, and reattachment. The previous WACK result below applies to the original package hash.

- [Revised package](../artifacts/store/fbb564e38a584fcbb8ba5d0937800ff1/NetPing_1.7.0.0_x64.msix)
- SHA-256: 3D3ECE7C2E56F06AE6CADFD0F7A0F3B488A87B83725CEAD68E20EC4035B28BD1
- [Regression log](../artifacts/pro-1.7-flush-layout-regression.log)
- [Packaging log](../artifacts/pro-1.7-flush-layout-msix.log)

## Original candidate

- MSIX: [NetPing_1.7.0.0_x64.msix](../artifacts/store/4382f9b8441f475a86096e4b1f78abb4/NetPing_1.7.0.0_x64.msix)
- SHA-256: `E311335C4B9A83E4C1ED2C89D3611F2A75F072B3181CC0F1E5A8948D6DB3F1E2`
- Existing Store product 9MWSJ6ZDCNR6. Identity ShubhamKasar.PulsePing, app ID PulsePing, publisher CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5, family ShubhamKasar.PulsePing_8m6m2qb7w4mwj.
- Version 1.7.0.0 is a local candidate. The source changes are in the Netping-Pro worktree and the informational version includes its baseline commit fe19b6a. The build ran from a working tree with local changes.
- [Listing draft and release notes](../packaging/Store/listing-draft.md) and [updated privacy wording](../PRIVACY.md).

## Windows checks

The earlier standalone preview was opened for the owner. An isolated native Windows QA build used the current source, real WinForms dialogs, temporary data and the Store compilation flag. The uninstalled 1.7 Store binary was also smoke-tested from the exact MSIX unpack tree. It opened a responsive Netping Pro window and exited with code zero on a normal close.

| Feature | Observed result |
| --- | --- |
| Status history | Native dialog showed Online and Offline. Live loopback supplied the first success. Injected failures exercised outages. |
| Alerts | Native settings enabled desktop alerts with a two-failure threshold. Injected failures and recovery produced exactly one outage and one recovery in history. Live SMTP delivery was not exercised. |
| Logging | A real accepted loopback probe produced a valid JSONL record, which persisted after the logger stopped. The harness supplied a new fixture path. |
| Aliases | Native dialog saved a test alias. The live monitor resolved it to 127.0.0.1 and received a response. |
| Favorite sets | Native dialog saved the configured target. The temporary library reloaded both sets and aliases. The host replacement path restored a paused monitor. The interactive replacement confirmation was not exercised. |
| Traceroute | Windows tracert reported a real loopback hop. The native dialog parsed it into the animated diagram and displayed its output. |

[Native checks](../artifacts/pro-1.7-native-checks.log) · [Exact Store payload smoke](../artifacts/pro-1.7-store-smoke.json) · [74 regression checks](../artifacts/pro-1.7-regression.log) · [17 Store channel checks](../artifacts/pro-1.7-store-checks.log) · [Packaging log](../artifacts/pro-1.7-msix-build.log)

## Submission status

MakePRI and MakeAppx pack/unpack passed, including identity and package version validation. The first WACK attempt exited before writing a report. The administrator retry tested the exact candidate with WACK 10.0.26100.9457 and returned overall PASS with PARTIAL_RUN=FALSE. The optional Blocked executables check reported FAIL. Preserve the [raw WACK report](../artifacts/pro-1.7-wack.xml) and review that advisory before upload.

The candidate is unsigned for Store submission. Installed upgrade and uninstall acceptance, email delivery with an authorized relay, and the broader native Windows matrix remain open. Publish the updated public privacy policy and confirm the status of the prior 1.6 submission before starting a new submission. The live Partner Center session could not be inspected during this pass because Edge remained minimized. No new submission, upload, certificate trust change or installation was performed by this task.
