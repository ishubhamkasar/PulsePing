# NetPing release validation — 21 November 2026

This report supersedes the blocked test matrix in `netping-rebrand-report.md`.
The owner chose to **leave the active submission unchanged** and send these fixes
as an update **after the current app is published**. This agent did not submit or
cancel certification. Partner Center was observed in certification with automatic
publication enabled before the final local package was uploaded. That submission
does not contain the local fixes documented here. Final package testing is deferred
to the next update; the local 1.0.5.0 artifact is not ready for submission.

## Candidate

- Branch: `codex/netping-rebrand`; Store version remains **1.0.5.0**.
- Identity: `ShubhamKasar.PulsePing`; application Id: `PulsePing`.
- Publisher: `CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5`.
- Final unsigned Store package: `artifacts/store/4804202a632e424fb2df77d32995a191/NetPing_1.0.5.0_x64.msix`.
- SHA-256: `FF5DA397BC3ADDB2D4000532E12AEF271117303B3561A2A01B0BDE3D2879F8D9`.
- Standalone: `artifacts/standalone/4c99f7d4c70343bdad5ef0e7135e4264/NetPing.exe`; SHA-256 `5500A6CCC624A77648995D8F7312E67DC9616089F4F2CFB690CB9B915641C1EB`.
- Legacy bridge: `artifacts/legacy-bridge/32fffa8ffaac4e84a7fef82c85d47763/PulsePing-v1.0.5-win-x64.exe`; SHA-256 `E6CAE4BCE55764A2A7C3579C1A8C95EADD86EC89E5C4E58F2151207A3C805799`.

No public GitHub release, tag, repository rename or website deployment was made.

## Repairs

Standalone updates now keep the old executable until the exact replacement process
acknowledges a responsive main window over an authenticated, current-user-only
named pipe. Failed startup stops only that child and attempts hash-checked rollback.
Recovery failures retain the backup. Repeated rollback cannot overwrite a newer
target. Store builds continue to reject standalone update entry points.

Native 200% display testing exposed fixed-pixel dashboard controls and a clipped
settings dialog. Card layout and owner drawing now use consistent logical DPI
coordinates; native child bounds and toolbar dimensions scale with the monitor.
The settings dialog defers autoscaling until all controls exist. The timeout was
changed to 750 ms, saved and observed on reopening the corrected dialog at 200%.

## Regression checks

| Check | Observed result |
| --- | --- |
| Final monitoring regression suite | 64/64 passed |
| Final known-defect suite | 8/8 passed |
| Final Store channel suite | 17/17 passed |
| Earlier standalone channel suite | 9/9 passed |
| Updater checks | 10 PASS groups |
| Recovery checks | Final standalone executable: 21/21, including a real published WinForms replacement |
| Final Store/standalone/bridge builds | Completed; no compiler warnings found in final build logs |
| Package identity and version | Preserved |

Logs: `artifacts/release-*.log`, `artifacts/dpi-*.log`, `artifacts/final-*.log`.
Earlier results are explicitly distinguished from checks rerun after the DPI fixes.

## Local Windows installation and upgrade

Host: Windows 11 Home 10.0.26300, x64. Microsoft Windows SDK/WACK
10.0.26100.9457 was installed from Microsoft's signed official installer with
owner approval. No Windows security policy was changed and no security product
was disabled. Existing unrelated applications and repositories were preserved.

The initial inventory found no installed PulsePing/NetPing package or application
data at the checked legacy, renamed and package paths. Inventory evidence is in
`artifacts/local-test-backup/dbe99ccf80a24602940d31520cdd66ef/inventory.json`.
Only synthetic loopback host-list data was introduced. Copies were saved before
uninstall tests.

The original recovery candidate and the first DPI candidate both upgraded from
the compatible signed PulsePing 1.0.4.0 baseline to NetPing 1.0.5.0. There was one
package entry, the family identity remained unchanged, and the LocalState fixture
retained SHA-256 `F68F3254CB10D568C27BECC83B413C8D7776F98B47F24B8C1389A46FB41B2EC4`.
The recovery candidate also passed uninstall, reinstall and a native launch after
reinstallation. These results do not yet certify the final dialog-fix package.

## Icons, screenshots and display scaling

The teal target/hexagon executable icon was observed in installed window title
bars. Existing 64 package PNG resources and multi-resolution ICO remain in use.
StartApps reports NetPing under the preserved application identity. Full Start
menu/taskbar visual verification is not claimed: File Explorer tool access was
not approved.

The original package's 200% layout failed and was repaired. The corrected
dashboard was observed at 100%, 125%, 150% and 200%; the corrected settings dialog
was observed and edited successfully at 200%. Original Windows scale **125%** was
restored. This was a single-monitor scale transition test, not a multi-monitor
matrix or a Windows 10 test.

`artifacts/screenshots/netping-final-ten-hosts.jpg` is an unobstructed genuine
capture from the final-source Store development payload: ten local loopback
addresses, 127.0.0.1 through 127.0.0.10, all online. They are not ten remote devices.
Four earlier genuine screenshots are already saved in the Partner Center draft;
the new capture has not yet replaced the draft image.

## WACK findings

The first complete run returned **WARNING**, not PASS: 22 PASS, one optional
Blocked executables FAIL and one DPIAwarenessValidation WARNING. Report:
`artifacts/local-msix-test/52c115830ffa45fcab3cad1e173a5792/wack-report.xml`.
Exit code zero only indicates completion.

The DPI test reported that it could not process the installed executable. An
independent resource read found its embedded PerMonitorV2 declaration, and
GetProcessDpiAwareness returned 2 with HRESULT 0 for that installed process.
This evidence does not rewrite the WACK result; native visual testing separately
found and repaired the actual layout defects above.

The optional executable test flags Process.Start/ShellExecute/CreateProcess
references and short strings in bundled .NET libraries. Application-owned launch
sites are in the standalone updater and are blocked in the Store channel. The
payload contains NetPing.exe and the .NET createdump.exe, not cmd/PowerShell/bash.
No runtime components were removed to silence the analyzer. Microsoft documents
optional Desktop Bridge tests as informational and not Store onboarding gates:
https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-desktop-bridge-app-tests
The raw FAIL remains recorded; it is not represented as a passing test.

The final candidate still requires its own complete WACK run and findings review.

## Privacy and Store draft

Anonymous HTTP checks returned 200 for both required public URLs:
https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md and
https://github.com/ishubhamkasar/PulsePing/issues. Evidence:
`artifacts/public-url-check.json`. The live GitHub connector confirmed that the
public policy distinguishes Store-managed updates from standalone GitHub updates;
the web search cache contained a stale pre-correction copy. Public policy still
uses PulsePing branding. Local NetPing naming and recovery documentation are newer
than the current public standalone release and have not been published.

Earlier Partner Center status was NetPing, In draft, with all six sections
Complete: free/all markets, Utilities & tools, owner-completed age ratings and
automatic publication after approval. On returning to update the package, the
overview instead showed **In certification**, pre-processing in progress, and
automatic publication enabled. This agent did not initiate that submission.
Evidence: `artifacts/store-certification-observed.jpg`. The final rebuilt package
has not been uploaded. No Store edits were performed after observing that state.
The owner explicitly instructed this agent to leave the active submission unchanged
and send the update after publication. Preserve that decision; do not cancel,
replace, submit again or change its publication timing.

## Temporary certificates and outstanding work

- E6705B05E2B14986D96269153721C2C03FE8A519: removed after first test cycle.
- 31EDC40F0284C84D8C5AEAD745BCEF74291E2F2D: removed by the later approved
  cleanup-only administrator operation; exit code zero.
- 9B9E9442EC77DF5A6D6F50B357DF2393F35BA919: explicitly approved by owner;
  Windows UAC cancelled before import; not trusted or installed. Test artifacts are under
  `artifacts/local-msix-test/5cd3a5ab3b6d4f8ebc0d3a2e773f3093`.

All three private keys were destroyed after signing. Trust is limited to Local
Machine Trusted People, never Trusted Root. Final read-only verification confirmed
the test package and all three certificates are absent. Evidence:
`artifacts/local-msix-test/5cd3a5ab3b6d4f8ebc0d3a2e773f3093/final-environment-check.json`.
Microsoft SDK/WACK remain installed as approved; no unrelated applications were removed.

The previous test package was removed before the cancelled UAC prompt; its
synthetic LocalState was backed up under the final test artifact folder. After
the owner's deferral, final certificate import/install was abandoned. A cleanup-only
administrator operation completed for the remaining superseded certificate.

Signed/unsigned payload comparison verified 356 unchanged entries, excluding
signing metadata; all 64 package PNG resources remain present. The final signed
copy was prepared but never installed after the owner deferred the update.

Outstanding: final installed-package/WACK checks, shell icon visual checks,
latest package/screenshot draft replacement and certification decision. Windows
10 and a real published old-standalone-to-bridge upgrade were not tested; the latter
remains a standalone-release limitation and is not a Store updater code path.

When the owner resumes the post-publication update: verify the published version,
select a higher package version through the release process, rebuild from this
checkpoint, complete signed-package and WACK validation, then create a new Store
update with the genuine screenshot. Do not upload this same-version local artifact
as if it already passed those final checks. No automatic monitoring or future
submission was scheduled.
