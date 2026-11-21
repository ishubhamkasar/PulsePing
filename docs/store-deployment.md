# Microsoft Store development preparation

This is an isolated development candidate based on WS03 `d49a8ca`, not an approved
release. Application version stays **1.0.4**; package version is **1.0.4.0**.
The proposed 1.0.5 increment requires stabilization and separate approval.

## Product identity

On 2026-11-21, authenticated Partner Center listed only W.I.R.E, including the
show/hide-products view. PulsePing availability was confirmed and its name reserved.
Product: **9MWSJ6ZDCNR6**. Submission 1 draft: **1152921505702467016**.
Exact identity values copied from Product identity are in
`packaging/Store/identity.json`. Publisher display name is **Shubham Kasar**;
KasarX is branding, not a substitute publisher identifier.
The reservation page states that submission is needed within three months to keep
the reservation. No certification or publication is authorized.

## Packaging choice

Use Microsoft's supported manual desktop MSIX workflow: self-contained .NET publish,
an AppxManifest, assets, and Windows SDK MakeAppx. This fits the existing SDK-style
WinForms project without adding a Visual Studio-only packaging dependency.
It creates a single x64 MSIX, not a bundle or an msixupload crash-symbol archive.

The manifest uses Windows.Desktop, Windows.FullTrustApplication and runFullTrust.
No elevation, services, startup task or broad-filesystem capability is requested.
Minimum Windows build is 17763 (Windows 10 1809), a packaging floor rather than a
claim that every historical Windows 10 edition is currently supported. The
MaxVersionTested field is compatibility metadata, not completed UAT evidence.
Windows 10/11 support must be checked against .NET and Windows servicing policies
and proved in the actual compatibility matrix before listing publication.

## Build

Use PowerShell 7, stable .NET 10 SDK compatible with global.json, and x64
MakeAppx from the Windows SDK. Select a per-user SDK in the current shell if needed.
No machine PATH, security setting or certificate trust changes are required.

```powershell
./scripts/Build-Store.ps1 -IdentityPath ./packaging/Store/identity.json -MakeAppxPath '<absolute path to x64 makeappx.exe>'
# Offline/account-discovery fallback; creates no manifest/package:
./scripts/Build-Store.ps1 -PayloadOnly
```

Each invocation creates a fresh `artifacts/store/<id>/` tree, including independent
build intermediates. Standalone scripts and their outputs remain unchanged.
No trimming or single-file extraction is used for MSIX. The runtime, WinForms and
System.Drawing assemblies are shipped with the payload; customers need no SDK or
separate .NET installation. Package assets are derived from the existing ICO with
`scripts/New-StoreAssets.ps1` (44, 50 and 150 pixel square PNGs).

Build-Store requires nonblank, source-attributed identity inputs, inserts them via
XML APIs, runs MakeAppx semantic validation (never `/nv`), unpacks the result and
compares identity/publisher/version with the inputs. `package-evidence.json` records
the SHA-256 and candidate status. This validates structure, not certification.
The script does not sign, install, trust certificates, upload or submit.

## Update isolation and storage

`DistributionChannel=Store` defines STORE_BUILD. Such binaries disable the GitHub
updater even outside their MSIX. For other builds, GetCurrentPackageFullName allows
standalone updates only for APPMODEL_ERROR_NO_PACKAGE (15700). Packaged binaries
and unexpected identity errors disable updates. Identity indicates packaging,
not proof of Store acquisition; sideloaded packages are also protected.

The UI suppresses startup/manual checks and replaces the update menu with a
disabled Store-managed message. Independent guards protect release checks,
downloads, installer startup and the installer helper. `--apply-update` in a Store
build exits without invoking the installer. No filename-based detection is used.
Standalone consent, SHA-256 checks, URL checks and replacement code are retained.
Its existing restart-health/rollback limitation remains the WS05 issue documented
in v1.0.5-plan.md; this change does not claim to repair it.

Source audit: normal monitoring/theme/settings behavior has no automatic install-
directory writes. Host export writes to the user-selected Save dialog path.
Standalone updater staging uses LocalApplicationData/PulsePing/Updates; all entry
points to installation-directory write probes and replacement are blocked in Store
builds. Settings/themes and monitoring history are currently in-memory. There is no
new persistent profile to promise migration for. Test exported files, packaged file
redirection, uninstall and upgrade data behavior in a VM before release.

## Automated checks

```powershell
./scripts/Test-Baseline.ps1
dotnet run --project tests/PulsePing.StoreChecks/Checks.csproj -p:DistributionChannel=Store
dotnet run --project tests/PulsePing.StoreChecks/Checks.csproj -p:DistributionChannel=Standalone
dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj -- --known-defects
```

The channel suite uses linked production code and two separate compilations.
Store tests reject check/download/install calls before metadata/filesystem access,
exercise startup/manual UI guards and the actual update-command entry point. The
standalone suite verifies the real Windows no-package API result. Identity error
classification is tested independently. Existing HTTP fixture tests still verify
standalone downloads and checksum/consent-adjacent behavior without real installs.

## Release gates

1. Coordinate with Master Hub before integrating a stabilized WS04/release branch.
   Keep this branch isolated; do not merge, push, tag or release it yet.
2. D06/D07 import validation and D08 dashboard overflow now pass automated checks.
   Complete installed native UAT; see `store-candidate-1.0.5.md` for current evidence.
3. In an owner-provided disposable Windows test environment, sign with an approved
   development certificate matching the exact Publisher or use an approved
   development registration workflow. Do not trust a certificate machine-wide
   without explicit owner approval. Never put private keys in Git.
4. Test actual installed MSIX launch, ICMP to authorized targets, pause/resume,
   themes/settings, detached windows, pinning/focus, import/export, DPI, Windows
   10/11, install/uninstall and upgrades. Verify no GitHub requests or replacement.
5. Install/run Windows App Certification Kit in that environment and retain results.
6. Finalize listing artwork, stable public privacy/support URLs, age ratings,
   markets/pricing, declarations and full-trust justification with the owner.
7. Candidate 1.0.5.0 is built; validate the exact installed package before certification.
   The owner authorized submission once validation and required owner decisions are
   complete. Do not submit while the current report lists open release blockers.

## Microsoft references checked 2026-11-21

- [Manual desktop MSIX](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion)
- [MakeAppx validation](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool)
- [Store package requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements)
- [Store images](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images)
- [.NET Windows support](https://learn.microsoft.com/en-us/dotnet/core/install/windows)
