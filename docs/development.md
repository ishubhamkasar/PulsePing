# Development and validation

WS03 retains application version **1.0.4**. Run from the repository root on
Windows x64 with PowerShell 7 and the .NET Windows Desktop SDK components.
The headless tests still instantiate WinForms controls and require Windows;
they are not cross-platform tests or visual smoke tests.

## SDK selection

`global.json` requests stable SDK **10.0.404** with `latestFeature` roll-forward
and `allowPrerelease: false`. This selects an installed stable SDK at or above
10.0.404 within **10.0**, including newer feature bands. It does not accept older
SDKs, previews, 10.1 or 11.0. See Microsoft's
[SDK matching rules](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json).

This deliberate bounded roll-forward accommodates the existing Actions
`dotnet-version: 10.0.x` setup, which installs the current stable 10.0 SDK.
The workflow itself is unchanged. A runner with only an older SDK must update;
we do not silently fall back. Reproduction of the WS01 environment uses exactly
10.0.404. Record `dotnet --info` with validation results; allowing servicing
updates does not promise bit-identical binaries across SDK versions.

If `dotnet` resolves to a runtime-only installation, select the per-user SDK
in the **current shell**. On the original baseline workstation the existing,
ignored helper remains usable:

```powershell
. ./artifacts/milestone1/Enter-Dev.ps1
dotnet --info
dotnet --list-sdks
```

That helper is not a fresh-clone dependency and must not be committed (it contains
a workstation-specific path). Elsewhere, use the explicit path to your installed
`dotnet.exe`, or prepend its directory to the current process PATH. Do not change
execution policies, machine-wide SDKs or persistent PATH for these checks.

## Default validation

```powershell
dotnet restore src/PulsePing.Native/PulsePing.Native.csproj
dotnet build src/PulsePing.Native/PulsePing.Native.csproj -c Release --no-restore
pwsh ./scripts/Test-Baseline.ps1
```

The script runs the original updater checks and then the new regression project.
It stops on failure and throws a terminating error (nonzero exit from `pwsh`).
No test failures are caught and converted to success by this script.
Equivalent individual commands:

```powershell
dotnet run --project tests/PulsePing.UpdateChecks/Checks.csproj
dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj
```

The original updater test source is unchanged: seven PASS output groups cover
ten explicit scenario checks (several checks are bundled in the final group).
The regression suite reports **61 tests** (13 baseline, D01–D05, 23 lifecycle and 20 ownership
checks), pass/fail totals and zero skipped tests.
Use `dotnet run`, not `dotnet test`: these are dependency-light console runners,
not test-adapter projects. Neither suite participates in production packaging.
Existing CI runs the original updater suite only; wiring the new suite into CI
is a future separately reviewed change, not implied by this workstream.

## Known defects: intentionally red

```powershell
pwsh ./scripts/Test-Baseline.ps1 -KnownDefects
# Or, for direct runner exit status:
dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj -- --known-defects
```

On WS03, **5 tests pass and 3 fail**, and the runner exits **1**. D01–D05 also
run in the default suite; all eight remain available here for comparison with
WS01, where all eight failed. Each assertion specifies repaired behavior and prints actual
evidence. Failures are not skipped, swallowed, or reported as successful tests.
Unexpected passes are printed as PASS and must be reviewed; after an approved
repair, move that case into the default suite. Unknown arguments exit 2.

## Test architecture and limits

`PulsePing.RegressionChecks` compiles the current `src/PulsePing.Native/*.cs`
directly via linked Compile items. There is no copied production implementation,
source snapshot, generation step or modified application project. It uses its
own entry point, separate output assembly and reflection to inspect private
state. Renames will fail visibly instead of silently losing coverage.

Test-only global aliases substitute these boundaries in that compilation:

- `Form`: real WinForms subclass whose Show/Activate/modal display is suppressed.
  This permits production detach/reparent logic without displaying windows or
  triggering MainForm's Shown startup update check.
- File dialogs: return a temporary fixture path; production JSON/file handling
  still executes. Message boxes record errors and always decline consent.

Real monitor methods, statistics updates, collections, import/export and layout
execute. This is an **instrumented source-level test**, not a binary/UI end-to-end
test. The form substitute does not prove native focus, pinning, rendering, close
events or DPI behavior. The original updater suite tests real UpdateChecker
with an injected HTTP handler. Its optional `--live` mode is not used here.

Monitoring uses the real production MonitorSession with injected IPingTransport,
manual IMonitorScheduler and clock. The transport deliberately ignores cancellation
so generation checks must reject stale results. No test ping sends network traffic.
Tests execute sequentially on an STA thread using a controlled SynchronizationContext.
WinForms context auto-install is disabled only in the test runner. Controlled completions are pumped
with a bounded 3-second deadline; a timeout fails instead of waiting indefinitely.
No sleep chooses when a ping reply arrives. Large-layout tests use a fixed client
viewport, not a required display resolution. Fixture paths are unique temporary
directories retained and printed for diagnosis; they contain synthetic hosts only.
Paused imports never start monitoring. No updater installation/replacement is run.

The remaining display/dialog aliases must be reviewed if production starts using
new display APIs. Native threading/rendering observations and test limits are
recorded in [WS02 monitoring](ws02-monitoring.md).

## Standalone packaging without losing prior artifacts

The original `scripts/Build-Release.ps1` removes `artifacts/publish-win-x64`
and replaces `artifacts/PulsePing1.0.exe`. Inspect these paths first. Preserve
existing outputs by moving them to a new, uniquely named directory under
`artifacts/` before running it; never delete baseline backups. Resolve absolute
paths and verify they are inside this repository's artifacts directory before
moving anything. Alternatively publish into a fresh directory for investigation,
but validate the original script for a packaging checkpoint.

```powershell
# Only after inspecting/preserving existing outputs:
pwsh ./scripts/Build-Release.ps1
(Get-Item artifacts/PulsePing1.0.exe).VersionInfo.FileVersion
Get-FileHash artifacts/PulsePing1.0.exe -Algorithm SHA256
git diff -- src .github/workflows
git status --short
```

The executable must remain version **1.0.4.0**, x64 and unsigned for WS03.
Build outputs, logs, caches, downloaded SDKs and workstation paths stay untracked.

WS03 ownership contracts, current counts and the desktop validation blocker are
recorded in [WS03 ownership](ws03-ownership.md).
