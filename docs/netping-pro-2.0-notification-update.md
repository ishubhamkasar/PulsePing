# Netping Pro 2.0.1 notification update — 11 December 2026

## Live confirmation — 12 December 2026

Partner Center now confirms submission 4 is the current live Store presence: “Your latest product is now available on Microsoft Store.” This is the submitted 2.0.1.0 update. Certification and publication have completed. [Observed live status](../artifacts/notification-2.0.1-live-state.txt). Monitoring is complete.

## Confirmed submission

Netping Pro 2.0.1.0 was uploaded, validated and submitted to Microsoft Store on 11 December 2026. Partner Center confirms **Update in certification**, submission 4 (1152921505702682179), with publishing set to begin as soon as certification passes. It is not yet confirmed live. [Partner Center](https://partner.microsoft.com/en-US/dashboard/products/9MWSJ6ZDCNR6/overview) · [Observed submission state](../artifacts/notification-2.0.1-submission-state.txt).

The exact final package completed Windows App Certification Kit 10.0.26100.9457 with **OVERALL_RESULT=PASS**, **PARTIAL_RUN=FALSE**, and **APP_VERSION=2.0.1.0**. There were 23 passes and one optional Blocked executables failure, reporting bundled runtime strings and process-launch API references. [Final WACK report](../artifacts/notification-2.0.1-wack.xml).

Uploaded SHA-256: `7D6BF5BE7E7AD900E896F8F8AD9FB601EAC8325054BB5E2D733A515BE3892165`. Partner Center replaced the superseded 2.0.0.0 package for the same desktop devices. English release notes now describe the four-notification limit and two consecutive results per host. Existing pricing, availability, ratings and publishing settings were retained. The public [privacy policy](https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md) was verified to include optional SMTP disclosures.

The following sections retain the preparation history; their earlier pending statuses are superseded by this confirmed submission.

## Store submission follow-up

Partner Center was inspected on 11 December 2026: submission 3, modified 2 December, is live with package 2.0.0.0. A new submission 4 draft was created (ID 1152921505702682179). The fix therefore needs a higher version; project and manifest were advanced to 2.0.1 / 2.0.1.0.

- [Final 2.0.1 MSIX](../artifacts/store/713a024407024a5e9f4652bf41226a36/NetPing_2.0.1.0_x64.msix)
- [Final package evidence](../artifacts/store/713a024407024a5e9f4652bf41226a36/package-evidence.json)
- [Final packaging log](../artifacts/notification-2.0.1-msix.log): build and pack/unpack validation succeeded.
- The earlier 2.0.0.0 notification-fix package completed WACK with overall PASS and PARTIAL_RUN=FALSE; its optional Blocked executables check failed. [Report](../artifacts/notification-fix-wack.xml).
- WACK was started again for the exact 2.0.1.0 package. Windows displayed a native User Account Control prompt for Microsoft Windows, blocking computer input. This final certification run awaits that prompt. No 2.0.1 package upload or Store submission has occurred yet.

The remaining text records the preceding 2.0.0.0 candidate preparation.

Prepared from the existing locally modified Netping-Pro worktree. The project and manifest already specified 2.0.0 / 2.0.0.0; this update preserves those versions and the existing Store identity. Earlier 1.7 candidate documents describe older packages.

## Changes

- At most four desktop status notifications are visible. Additional notifications queue until a visible notification is dismissed or expires. Remaining notifications reposition at the bottom-right corner.
- Each host confirms DOWN after two consecutive failed accepted probes and UP after two consecutive successful accepted probes. Alternating results reset the streak; stable status does not repeat notifications. Pausing or changing targets clears confirmation state.
- Optional outage alerts retain their configurable failure threshold; recovery also requires two successes. Raw probe statistics and logging still record every accepted result.
- Updated the Store listing draft and release notes.

## Package and validation

- [Store MSIX](../artifacts/store/2a133c651fab49ed8559a36b9beb0972/NetPing_2.0.0.0_x64.msix)
- SHA-256: `3EBF051EAA036132785181CE2E9ACAF431051DD75495CBB008022B2E52858B83`
- [Identity and package evidence](../artifacts/store/2a133c651fab49ed8559a36b9beb0972/package-evidence.json)
- [Source file hashes](../artifacts/notification-fix-source-files.csv)
- [Regression checks](../artifacts/notification-fix-regression.log): 77 passed, zero failed or skipped, including actual WinForms toast stacking and queue promotion plus per-host confirmation and stale-result checks.
- [Store-channel checks](../artifacts/notification-fix-store-checks.log): 17 passed.
- [Packaging log](../artifacts/notification-fix-msix.log): MakePRI, MakeAppx semantic validation, pack/unpack, identity and version checks passed.
- [NuGet audit retry](../artifacts/notification-fix-audit.log): restore with vulnerability auditing enabled passed after retrying with network access. The initial packaging run logged NU1900 because its vulnerability-service request was blocked.
- Windows App Certification Kit was invoked for this exact MSIX but did not produce a report during this run. Certification validation remains pending; no WACK pass is claimed for this package.

## Submission status

This is a prepared unsigned Store candidate; it has not been uploaded or submitted by this task. Existing Store product: 9MWSJ6ZDCNR6. The package retains ShubhamKasar.PulsePing and its publisher identity for an update to the existing product.

The earlier candidate's outstanding items still require verification before publication: current Partner Center submission/version status, public privacy policy matching optional SMTP behavior, installed upgrade/uninstall acceptance, and authorized SMTP delivery. Earlier package WACK and native smoke results are not evidence for this exact package.
