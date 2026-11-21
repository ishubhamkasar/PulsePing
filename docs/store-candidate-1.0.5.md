# PulsePing Store candidate 1.0.5.0 — 2026-11-21

Status: development candidate; NOT certified, submitted for certification, or published.
This report supersedes the earlier 1.0.4 checkpoint for the work described below.

## Package and branding

Candidate: `artifacts/store/3c291f2f459a4246a51aafad3db24cea/PulsePing_1.0.5.0_x64.msix`

SHA-256: `F15A3639E19915DE81D2F5308BA6A6B84797FA2898AD8EB1E62924277BB26FD1`

Self-contained .NET 10 Windows x64 Store build. Identity remains
`ShubhamKasar.PulsePing_8m6m2qb7w4mwj`. MakePRI generation, MakeAppx semantic
packing validation, and unpacking passed. Package is unsigned locally.

The owner-selected teal hexagon target in `App Logo/PulsePing_StoreListing_300x300.png`
is preserved under `packaging/Store/Branding/AppLogo.png`. Generated 64 PNG resources:
base logos, 100/125/150/200/400% scale variants, and target-size variants including
unplated/light-unplated. The multi-resolution executable ICO contains 16–256px frames.
Existing manifest resource paths resolve to the new art and the package contains
resources.pri. All PNGs decode with square dimensions. The visual size sheet was
reviewed, and native main/detached title bars display the new icon.

Not yet verified: installed Start menu/taskbar shell icons, icon-cache refresh after
upgrade, and actual Windows DPI changes. Generated scale resources do not substitute
for these tests. The 600px tile is resampled from the approved 300px source.

## Fixes and automated validation

- Reject oversized (>64), null/malformed host entries and invalid timing before
  clearing a running session. Three additional baseline regression cases preserve
  existing hosts on rejection.
- Keep large dashboards accessible via scrolling and avoid stale scrollbars after
  resize/restore using suspended layout and a reentrancy guard.
- Widen monitor settings so the milliseconds label is not clipped; visually verified.
- Baseline regression: 64/64 passed.
- Known-defect suite: 8/8 passed, including D06/D07/D08.
- Updater fixture suite: all seven reported groups passed.
- Store distribution guards: 14/14 passed.
- Standalone distribution guards: 6/6 passed.
- `git diff --check`: passed (line-ending conversion warnings only).

Logs: `artifacts/store-final-{regression,defects,channel,standalone}.log` and
`artifacts/store-rebuild3.log`.

## Native UI and screenshots

Ran the unpackaged Store payload on the current Windows host. Verified authorized
loopback ICMP replies, statistics, pause/resume, light/dark presentation, interval
change to two seconds, detached monitoring, pin state and reattachment. Final rebuild
visually confirms corrected settings and new main/detached icons. These observations
are not installed-package UAT or a Windows 10/11 compatibility matrix.

Two genuine 1562x903 captures of light dashboard and dark paused monitoring were
uploaded to the English listing. Original capture bytes were JPEG despite the
requested .png filename; the accepted `*-store.png` files are format conversions
without content edits. No synthetic UI screenshots were generated. Captures show
the preceding 1.0.5 payload before the settings-only width correction; the dashboard
is unchanged. Files are under `artifacts/store-evidence/`.

## Public URLs and Partner Center

Privacy and support URLs were verified publicly accessible without authentication:

- https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md
- https://github.com/ishubhamkasar/PulsePing/issues

Corrected public privacy policy explicitly separates standalone GitHub update traffic
from Microsoft Store-managed updates, which disable GitHub checks/downloads and
executable self-replacement. Published documentation commit:
`dcb68822228638df80c607249afbfe5aef33d942` on main. No application code was pushed.

Product `9MWSJ6ZDCNR6`, Submission 1 `1152921505702467016` remains a draft.

- Properties: saved Complete; Utilities & tools, privacy/support URLs.
- Pricing: saved Complete as proposed draft; Free, all 240 current markets, no trial,
  no IAP/subscription add-ons. Future-market auto-enrollment disabled. Final owner
  commercial confirmation remains pending.
- English listing: saved Complete; factual description, feature, short description,
  two real desktop screenshots, approved 300px logo and abstract 1920x1080 hero.
- Submission options: saved Complete; full-trust desktop/ICMP justification and
  test instructions. Publication option remains as soon as certification passes.
- Age questionnaire: answered from source capabilities and previewed. Preview
  includes Everyone/PEGI 3. NOT saved or assigned: IARC terms/adulthood declaration
  awaits owner confirmation; the checkbox remains unchecked in the original tab.
- Replacement 1.0.5.0 uploaded and saved; overview verified **Validated / Complete**.
  The old 1.0.4.0 draft package was superseded. A stale 99% upload indicator cleared
  after refreshing; saved overview confirmed the final result. Submission remains
  **In draft**, Age ratings **In Progress**, and Submit for certification disabled.

## Release blockers

1. Owner-provided disposable test machine/VM or an explicitly approved trusted
   signing/development registration setup. No certificate was created or trusted.
   Actual MSIX installation, upgrade from the old version, uninstall, exported-file
   preservation, packaged behavior and installed shell branding remain untested.
2. Complete native UAT in that environment, including import/export dialogs, large
   dashboard interaction and supported Windows/DPI combinations. Automated coverage
   does not replace those acceptance checks.
3. Windows App Certification Kit is unavailable in the current environment; run it
   against the final installed candidate and retain its results.
4. Final owner pricing confirmation and acceptance of IARC terms/adulthood statement.
5. Partner Center still warns runFullTrust requires approval. Package acceptance is
   not certification approval.

Manifest floor 17763 is a compatibility declaration, not a support claim. .NET 10
supports specific in-lifecycle Windows editions; check the release matrix before
claiming blanket Windows 10 support:
https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md

The separate standalone updater restart-health/rollback limitation documented in
`v1.0.5-plan.md` remains unresolved. Its entry points are blocked in the Store build.
No certification submission should occur while the above release gates remain open.
