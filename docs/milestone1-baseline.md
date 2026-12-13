# Milestone 1 baseline (sanitized)

Assessment accepted before WS01, November 19, 2026.
Repository: https://github.com/ishubhamkasar/PulsePing (public, GPL-3.0-only).
Baseline main: `08d8815dc7a0453492e169d5332be4e0d5ccfdf4`.
Published/application version: **1.0.4**; tag v1.0.4 points to `d6342bf`.
Main is one workflow-filename commit ahead of that tag.

Validated on Windows x64 build 26300, PowerShell 7.6.9, per-user stable .NET SDK
10.0.404 (runtime 10.0.15). Restore, Release compile and standalone publish passed
with zero compiler warnings/errors. Existing updater checks passed. Machine-wide
.NET 9 runtime and execution policies were retained. SDK first run created an
untrusted development HTTPS certificate; no trust operation was performed.

Standalone artifact: x64, FileVersion 1.0.4.0, 116291726 bytes, unsigned.
SHA-256: `D153C5F565C445A149F80E554D37274D5AFF271C3ED2C10D755C18C64B860FB0`.
This identifies that local build, not a reproducible-hash claim for the release.

Actual desktop tests verified startup, simultaneous IPv4/IPv6 loopback monitoring,
ordinary pause/resume, localhost target change, detach/pin/reattach, theme
switching, opening/saving existing settings, About 1.0.4 and a manual update check
reporting 1.0.4 current. No update download/installation or external target scans
were performed. The test instance was closed.

Reproduced defects: late results after pause/clear/replacement; detached hosts
omitted from export/theme propagation; silent 65-to-64 import truncation; board
overflow with no scrolling. Installer health confirmation was absent by source
inspection, not exercised by replacing an executable. Existing tests cover only
UpdateChecker; the milestone synthetic harness was temporary, not checked in.

Not established: long-duration performance, Windows 10/DPI matrix, full malformed
import suite, settings boundary persistence, real-loss display, successful
all-docked file roundtrip or installer crash recovery. WS01 adds headless coverage
for some of these gaps; it does not replace desktop validation.

Original detailed evidence remains in ignored `artifacts/milestone1/`. It contains
local paths and is intentionally not promoted wholesale into source control.
