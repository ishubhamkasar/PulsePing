# Contributing to NetPing

Thank you for helping improve NetPing.

## Before contributing

1. Search existing issues before opening a new one.
2. Keep each pull request focused on one change.
3. Explain the user-facing behavior and the reason for the change.
4. Test on a supported Windows 10 or Windows 11 x64 system.

## Build and validation

See [development and regression testing](docs/development.md) for the SDK baseline,
the default validation suite and separately invoked known-defect checks. The
[proposed v1.0.5 plan](docs/v1.0.5-plan.md) records stabilization acceptance criteria.

Run:

```powershell
pwsh ./scripts/Build-Release.ps1
```

Confirm that `artifacts/standalone/<run-id>/NetPing.exe` starts successfully and that existing monitoring behavior still works.

## Project boundaries

NetPing accepts only targets explicitly entered by the user. Contributions must not add IP-range scanning, subnet discovery, automatic address enumeration, covert telemetry, credential collection, or security-control bypasses.

## License

By submitting a contribution, you agree that it is licensed under the GNU General Public License v3.0.
