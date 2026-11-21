# Store checkpoint validation — 2026-11-21

## Scope and account outcome

Isolated worktree: `../PulsePing-Store`, branch `codex/pulseping-store-msix-setup`,
base `d49a8ca7bc5ea915f26f856fd7d0f32650fe8e1a`. Original WS03 worktree clean and
unchanged. No integration, push, PR, tag, GitHub release or public deployment.

Chrome initially required sign-in; an authenticated Microsoft Edge Partner Center
session was available. PulsePing was absent from the product list including hidden
products. Availability succeeded; name was reserved as **9MWSJ6ZDCNR6** and
**Submission 1 / 1152921505702467016** was created and verified **In draft**.
Product identity and publisher were read directly and recorded in
`packaging/Store/identity.json`.

The initial upload was rejected by automatic approval review and cancelled. After
the owner renewed the deployment instructions (including draft upload) and opened
Partner Center, the exact candidate below was uploaded and the Packages section
saved. The overview now shows **Validated / Complete** for
`PulsePing_1.0.4.0_x64.msix`; Submission 1 remains **In draft**.

Partner Center reported one package acceptance warning: **runFullTrust requires
approval**. This is not certification approval. Desktop is the only selected
device family; automatic availability to future device families is disabled.
An initial setting action was blocked by automatic review as a possible expansion
of availability. Screenshot verification showed the option was already checked;
disabling that default and saving the narrower desktop scope succeeded.

Pricing/availability, Properties, Age ratings and Store listings remain Not
started; Submission options is Incomplete. Submit for certification is disabled.
No certification or publish action was taken.

## Build and automated evidence

Environment: Windows x64 build 26300, .NET SDK 10.0.404, runtime 10.0.15.
Microsoft.Windows.SDK.BuildTools **10.0.26100.9457** downloaded from NuGet into
ignored local artifacts; no system-wide SDK installation. MakeAppx reports that
version. WACK and Windows Sandbox were not found in the inspected standard paths.

| Check | Result |
| --- | --- |
| Existing updater suite | All seven PASS groups (10 scenarios) |
| Default WS03 regression suite | 61 PASS, 0 FAIL, 0 SKIP |
| Store-compiled channel checks | 14 PASS |
| Standalone-compiled channel checks | 6 PASS |
| Blank identity guard | PASS, refused before publish |
| Existing standalone Build-Release.ps1 | PASS, unsigned 1.0.4.0 |
| Store self-contained payload | PASS |
| MakeAppx pack, semantic validation enabled | PASS |
| MakeAppx unpack and exact identity/version comparison | PASS |
| Git whitespace check | PASS |
| Known-defect suite | 5 PASS, 3 FAIL; exit 1 as expected |

Known failures are still real release blockers:
D06 silently truncates 65 hosts to 64; D07 invalid entries replace the session;
D08 leaves 58 of 64 cards clipped at the tested viewport.

The initial Store test run exposed a test-order issue (WinForms initialization
after creating a form). Moving the production entry-point test before form
construction corrected the harness; all 14 checks then passed.
Sandboxed restores emitted NU1900 because NuGet audit could not reach its service.
The final MSIX publish ran with network access, restored successfully, and emitted
no such warning. No security checks were disabled.

## Candidate artifacts

MSIX: `artifacts/store/13fbdd91b1864199ae1ba67c9357fda7/PulsePing_1.0.4.0_x64.msix`

- Size: **50,951,496 bytes**.
- SHA-256: `5D7E6BFEF1374AE4493A8E4A5AE2A19399A7EED3DE8FC0BE2D46E00498EC2163`.
- Identity: `ShubhamKasar.PulsePing`.
- Publisher: `CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5`.
- Version: `1.0.4.0`, x64, unsigned development candidate.
- Full evidence: adjacent `package-evidence.json`; unpacked manifest in `unpacked/`.

Standalone: `artifacts/PulsePing1.0.exe`.
SHA-256: `BF05C748F2E3120D4DFF8AFCF85A2D32D252937444408AABA29BC24921F3CC71`.
Neither artifact is approved for distribution.

## Native evidence and limits

Interactive desktop testing used the initial **unpackaged Store-channel payload**
at `artifacts/store/0d4592a2584743258568f5579920e23e/payload/`.
The final package has the same application logic; subsequent project changes only
excluded old intermediate files from compilation. This is not installed-MSIX UAT.

- Launch and WinForms/System.Drawing rendering: observed.
- ICMP to explicit loopback `127.0.0.1`: Online, 1 ms displayed, 0% packet loss.
- Pause: Paused state with existing statistics retained; resume returned Online.
- Detached window: continued receiving replies; close reattached the monitor.
- Light/dark rendering: observed.
- Menu: disabled “Updates managed by Microsoft Store”; no standalone update item.
- Native settings dialog, import/export dialogs, pin/focus and DPI matrix: not run.
  Source-level regression tests cover several corresponding behaviors, not UI UAT.
- Actual package install, packaged launch/network/storage, uninstall and upgrade
  preservation: not run. No certificates were created or trusted.
- WACK: not run (not available in inspected toolchain).

Screenshots in ignored `artifacts/store-evidence/`: `partner-identity.png`,
`partner-draft.png`, `native-dark.png`. The application screenshot is real but
development evidence, not approved listing artwork. Recapture after stabilization.

## Remaining owner and release decisions

Replace this uploaded development candidate with the stabilized release candidate
before certification. Provide an approved disposable
Windows test environment and signing/registration method; machine-wide certificate
trust needs explicit approval. Confirm public privacy/support endpoints, category,
markets/pricing, IARC answers and any legal declarations. Listing copy, notes and
artwork requirements are prepared in `packaging/Store/listing-draft.md`.

Master Hub integration remains a gate; this checkpoint does not integrate WS04 or
claim WS03 acceptance. Resolve the three known defects, complete package lifecycle
and compatibility testing, run WACK, approve release version and final listing,
then request explicit certification submission approval. No premature version bump.
