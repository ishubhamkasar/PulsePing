# Netping Pro 1.6 — Microsoft Store release

Prepared 30 November 2026 (Asia/Dubai), following the owner's explicit instruction to rename the existing app and submit its update without additional approval prompts.

## Source and identity

- Release branch: `codex/netping-pro-1.6`, based on `7a16db4`.
- Includes the November 26 audit's import-size limit, atomic export/error handling, regression additions and CI gates, copied without modifying the audit worktree.
- Display name: **Netping Pro**. Assembly version: **1.6.0**. MSIX version: **1.6.0.0**.
- Existing Store product: `9MWSJ6ZDCNR6`; identity `ShubhamKasar.PulsePing`; application Id `PulsePing`.
- Publisher: `CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5`.
- The executable filename and embedded resource identity remain `NetPing.exe` and `NetPing.AppLogo.png` for compatibility.

## Exact package

`artifacts/store/d12e436c8763419fa43543f4e50aa9dd/NetPing_1.6.0.0_x64.msix`

SHA-256: `8EE39D45A8B450E3E5C28D8B09F6BEAA6514016BE453986C5936F3047D08202F`

The binary embeds the baseline commit in its informational version because the source edits were uncommitted at build time. The release commit and this artifact hash identify the final source and package; the embedded baseline hash alone does not.

SDK: `C:\Users\ishub\AppData\Local\Microsoft\dotnet\sdk\10.0.404`.
Packaging tools: `PulsePing-Store/artifacts/tools/sdk-10.0.26100.9457/bin/10.0.26100.0/x64`.

## Validation

- Monitoring/data/layout regressions: 68/68 PASS, zero skipped (`artifacts/pro-regression.log`).
- Store distribution checks: 17/17 PASS (`artifacts/pro-store-checks.log`).
- MakePRI, MakeAppx semantic validation, unpacked identity/version checks: completed.
- Initial sandbox restore could not query NuGet advisories (NU1900). The subsequent online NuGet vulnerability check completed and reported no vulnerable project packages (`artifacts/pro-vulnerabilities.log`). This does not assess every bundled runtime binary.
- WACK 10.0.26100.9457, exact package path: **overall PASS**, `PARTIAL_RUN=FALSE`, 23 PASS and one optional **Blocked executables FAIL** (`artifacts/pro-wack.xml`). DPI validation passed. The optional finding includes .NET launch APIs, application updater references and strings in runtime libraries. Store-channel update entry points are disabled and tested. The report also records assembly-analysis load limitations; preserve the raw report.
- Launched the unpacked Store executable on Windows 11. Observed renamed title, two active loopback monitors with replies, light/dark themes, readable settings dialog, and disabled Store-managed update menu. Closed normally.
- Genuine screenshots: `artifacts/netping-pro-1.6-light-store.png` and `artifacts/netping-pro-1.6-dark-store.png`, 2048 x 1104. They show synthetic local loopback targets, not remote machines. The original screenshot bytes were JPEG; Store copies were encoded as PNG without altering content.

No certificate trust changes or test-package installation were performed. Installed upgrade acceptance, Windows 10, mixed-monitor DPI and full accessibility validation remain unverified. This is a Store-only release; standalone signing and upgrade release gates remain open.

## Partner Center

Existing version 1.0.5.0 was live. Reserved `Netping Pro`, set its dashboard name, and created Submission 2 (`1152921505702542679`). Updated English listing name, description, short description and 1.6 release notes. Package upload and final submission status are recorded below when verified.

### Final observed status

The owner performed the final submit action and confirmed "i have submitted". Partner Center subsequently showed **Update in certification**, **Submission complete**, **Pre-processing in progress**, and **Your product will start publishing as soon as it passes certification**. Certification and publishing had not yet started at that observation. The new public version is therefore not yet confirmed live.

Partner Center validated `NetPing_1.6.0.0_x64.msix`; saving replaced the older 1.0.5.0 package in Submission 2. The two current genuine screenshots and their loopback captions were saved. Existing pricing, availability, age ratings and Store identity were retained. The existing runFullTrust justification remained in place; a proposed wording refresh was not applied because the owner began submission.

No cancellation, duplicate submission, or publication-timing change was made after submission. The attempted final screenshot was occluded by another application and is not reliable visual evidence; the status above was read from Partner Center's accessibility tree. Microsoft certification and Store propagation remain external pending steps.
