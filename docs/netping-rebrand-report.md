# NetPing rebrand validation — 2026-11-21

For subsequent repairs, native installation/DPI checks and current certification
status, see [release validation](netping-release-validation.md). The matrix below
is the historical rebranding checkpoint, not the latest release status.

NetPing was previously known as PulsePing. This is an isolated development
candidate, not a certified release. Version remains 1.0.5 / MSIX 1.0.5.0.
Branch: `codex/netping-rebrand`; baseline: `cc7710f`. The local checkpoint containing
this report is identified by `git log -1` on this branch. No push, tag or public
release was performed. Original PulsePing and PulsePing-Store worktrees remain.
Before-change inspection is in `netping-before-change.md`; no completed later
WS04 implementation was found among inspected branches/chats.

## Identity and implementation

| Item | Result |
| --- | --- |
| Public product | PulsePing → NetPing; remains free |
| Brand / legal author | KasarX / Shubham Kasar, unchanged legal attribution |
| Store product | 9MWSJ6ZDCNR6, existing product preserved |
| MSIX Identity Name | ShubhamKasar.PulsePing, unchanged |
| Publisher | CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5, unchanged |
| PFN | ShubhamKasar.PulsePing_8m6m2qb7w4mwj, unchanged |
| Application Id | PulsePing, unchanged for activation continuity |
| Executable / assembly | NetPing.exe / NetPing.dll; internal namespace PulsePingNative retained |
| Normal Product / FileDescription | NetPing Network Monitor / NetPing |
| Legacy bridge Product | PulsePing Network Monitor, deliberately retained for old updater checks |
| Data/cache | Existing JSON schema and PulsePing/Updates path retained; no destructive migration |

Program.cs updates user-facing titles/dialogs/messages and replaces the About
waveform with the embedded approved teal hexagon target. UpdateChecker,
UpdateDownloadDialog and UpdateInstaller update display text and support the
controlled legacy bridge. csproj, AppxManifest, Build-Release, Build-Store and CI
update output/display metadata. CI creates draft releases and does not overwrite
old assets. MonitoringSession, MonitoringAdapters and HostRegistry are unchanged.
Tests add release-selection and product-resource compatibility checks.

Current README, privacy/security/contribution/signing policies, development,
Store instructions and listing draft are updated. New migration and website
handoff documents explain retained identifiers and future edition options.
Historical milestone/release reports retain historical PulsePing names.
See `git show --stat` on the checkpoint for the exact changed-file inventory.

## Artifacts and icons

All paths below are relative to this worktree. Builds are unsigned and retained.

| Artifact | SHA-256 |
| --- | --- |
| artifacts/standalone/2f16e97c89c84165aee46871d5d43820/NetPing.exe | 265E7D9C4EAF242B31F2A1B83E0EDD744DC893A84AF7E6B48BAB3A302485C239 |
| artifacts/legacy-bridge/1eab1434444a4359bc40e78d045a880a/PulsePing-v1.0.5-win-x64.exe | 6D394ABA972ED979BE693D504491C0B7ED05572E2FA6D568108A475853486062 |
| artifacts/store/86b3c0a6d6454992b4441a70ae346b52/NetPing_1.0.5.0_x64.msix | 900A7F1EC3B531C3936D69F508A4117452F57D44F2D409893474550BE012BF0F |

Approved AppLogo.png, executable ICO and 64 square package PNG assets are preserved
from the verified Store baseline. They include scale 100/125/150/200/400 and
target-size variants; manifest references resolve and MakePRI/MakeAppx pass.
The approved teal icon is visible in the native title bar and About dialog.
Installed Start/taskbar caching and multi-DPI rendering remain unvalidated.

Final asset audit: all 64 PNGs match their scale/target-size filenames. ICO has
ten frames: 16, 20, 24, 32, 40, 48, 64, 96, 128 and 256 pixels. ICO SHA-256 is
5F6FAA12C2988E9F3340EE8C94A82E81723B12696B1B0A61562247883705BC8E;
approved source PNG SHA-256 is
FB46DBC7ED35CFFAF50CC25C65420B99C727D2C7A52AF11C223A3548E5709421.

Four genuine application screenshots are retained under artifacts/screenshots:
netping-ten-hosts.png (1591x953), netping-light.png, netping-dark.png and
netping-about.png (1562x903 each). Captured directly through native UI from the
unpackaged Store payload, converted to PNG without content edits. Ten-host image
shows 127.0.0.1 through 127.0.0.10 online, 1 ms displayed latency and 0% loss;
these are local loopback test targets, not ten external devices. Store caption
states that explicitly. Native import/export roundtrip retains all ten addresses,
intervals, timeouts and pause flags, including after detach/reattach.

## Automated and native acceptance matrix

PASS describes the evidence stated, not a broader installed-release claim.

| Required check | Status | Evidence / limit |
| --- | --- | --- |
| Application builds | PASS | Normal, legacy bridge and Store payload build successfully. |
| No unexpected compiler warnings | PASS | No C# warnings observed. Initial NU1900 vulnerability-audit network warning resolved by network-enabled force restore; logs retained. |
| NetPing title | PASS | Main and detached native titles observed. |
| About branding | PASS | NetPing 1.0.5, legal author, teal approved logo and Store update text observed. |
| Settings functional | PASS | Native settings dialog opens/saves without clipping; automated settings checks pass. Native changed-value timing still needs installed UAT. |
| Multi-host monitoring | PASS | Ten simultaneous local loopback targets online. |
| Statistics accuracy | PASS | Existing deterministic statistics tests pass; native loopback shows 1 ms/0% loss. |
| Import/export compatibility | PASS | Regression suite and native ten-entry semantic roundtrip pass; original fixture preserved. |
| Detached windows | PASS | Real running monitor detached with NetPing title and returned to dashboard, preserving all ten entries. |
| UI responsiveness | PASS | Native menus, themes, About, import/export and detach used while ten monitors run. |
| Taskbar logo | BLOCKED | Installed shell validation not performed. |
| Start logo | BLOCKED | No signed installed candidate available. |
| Windows application name | PASS | Native titles, EXE resources and package display metadata say NetPing; installed Apps list check blocked. |
| EXE product metadata | PASS | Normal and bridge resources match intended identities and version1.0.5.0. |
| Install/uninstall | BLOCKED | Requires approved disposable signed/registered Windows environment. |
| Existing user data survives actual upgrade | BLOCKED | Paths/schema unchanged; real old-to-new upgrade not run. |
| No duplicate app entries | BLOCKED | Identity retained; actual installed upgrade not run. |
| MSIX builds | PASS | MakePRI, MakeAppx semantic validation and unpack checks pass. |
| Store identity continuity | PASS | Name/Publisher/Application Id unchanged; existing product and reservations retained. |
| New display name | PASS | NetPing reservation and saved listing selection; manifest/native metadata match. |
| New icon assets | PASS | 64 package PNGs preserved; native icon/About observed; installed DPI check blocked. |
| Channel isolation | PASS | Store17/17; standalone9/9 linked-production checks. |
| Existing Store install upgrade | BLOCKED | Actual signed-package upgrade not run. |
| WACK/certification tests | BLOCKED | WACK unavailable in current test setup; structural validation alone is insufficient. |
| Previous monitoring tests | PASS | Regression64/64, known-defect8/8, no skips/failures. |
| Updater fixtures | PASS | 10 reported PASS groups, including three new compatibility groups; no destructive installation. |
| Known defects disclosed | PASS | Restart-health rollback limitation retained and documented. |
| Native Windows UAT where possible | PASS | Unpackaged Store-payload smoke tests above; full installed Windows10/11 matrix remains blocked. |
| Windows scaling matrix | BLOCKED | Installed 100/125/150/200% visual checks not run. |
| Real standalone old→bridge→new update | NOT RUN | Requires disposable environment and approved higher release version. |
| CI execution | NOT RUN | Workflow updated locally, not pushed or triggered. |
| Website changes/deployment | NOT RUN | Active owner workstream; exact handoff provided, deployment not authorized. |

Logs are artifacts/rebrand-*.log. Existing D06/D07 import and D08 layout regressions
pass. The older updater restart-health limitation remains a release blocker: a
successful Process.Start is treated as completion before healthy startup is proven.
No new monitoring-engine defect was demonstrated during this rebrand smoke test.

## Saved Partner Center status

Final native browser observation shows **NetPing**, **In draft**, with Pricing and
availability, Properties, Age ratings, Packages, Store listings and Submission
options all **Complete**. Package **NetPing_1.0.5.0_x64.msix** is **Validated**.
This means upload validation, not Store certification. No certification submission
was made during rebranding. The owner cancelled the previous submission.

NetPing was available, reserved for the existing product and selected in the
English listing; dashboard name is also NetPing. PulsePing reservation remains.
Description, short description, relevant keywords and full-trust justification
were updated. Four genuine NetPing screenshots replaced the old captures; the
ten-host screenshot is first and captioned as local loopback test addresses.
Approved Store icon/banner were retained. Existing free/all-market settings,
Utilities & tools category and public privacy/support URLs were retained.
The owner-completed age ratings remain Complete. No Pro product was created.

Initial parallel upload of same-version packages was rejected as a duplicate.
The old draft package was removed and saved, then the NetPing package uploaded
and saved successfully without changing version or package identity. Both local
artifacts remain intact. The runFullTrust approval warning remains for Microsoft's
certification review; the renamed justification is saved. The existing automatic
publication option was not changed; do not submit this draft while release gates
remain open. Public privacy naming updates remain local pending integration.

## Next steps

Use `netping-migration.md` for bridge, preserved-path and rollback details. Do not
claim migration safety solely from unchanged strings. Validate actual old standalone
and Store upgrades, user exports, uninstall, duplicate entries, shortcuts and DPI
in an approved disposable Windows environment. Run WACK and the supported OS matrix,
resolve restart-health recovery and coordinate integration with the development owner.
Review/integrate the public documentation naming changes through the existing repo.
Only then select an approved release version and submit certification. NetPing Pro
is documentation-only and has no UI, restrictions, billing or separate Store product.
