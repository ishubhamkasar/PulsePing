# Netping Pro

Netping Pro was previously known as PulsePing.

Netping Pro is a native Windows application for monitoring the reachability, latency, and packet-loss behavior of individual network hosts. It was created and developed by Shubham Kasar.

Netping Pro monitors user-selected hosts and traces routes to one selected destination at a time.

## Features

- Monitor several explicitly entered hosts at the same time.
- Animated ping responses and recent latency history.
- Session status history and configurable desktop or STARTTLS email outage alerts.
- Optional local JSON Lines probe logging.
- Export host lists as Excel, text or JSON. Scan Word, Excel and text files locally for IP addresses to add as paused monitors.
- Saved host aliases and named favorite sets that load paused for review.
- Cancellable traceroute with a live animated hop diagram and text results.
- Average latency, packet-loss, and interval statistics.
- Pause and resume each monitor independently.
- Open a host in an independent pop-out window.
- Pin a pop-out window above other applications.
- Check GitHub Releases quietly in the background on every launch, with a notification when an update is available. Manual checks are also available.
- Download approved updates inside Netping Pro with progress and cancellation, then choose Install and restart after checksum verification.
- Light and dark themes.
- Single-file, self-contained Windows x64 release.

## Requirements

- An in-support Windows 10/11 x64 edition supported by .NET 10; installed compatibility UAT remains pending.
- The .NET 10 SDK is required only when building from source.

## Build from source

From PowerShell at the repository root:

```powershell
pwsh ./scripts/Build-Release.ps1
```

The unsigned standalone executable is written to `artifacts/standalone/<run-id>/NetPing.exe`. It is self-contained, so end users do not need to install .NET separately.

GitHub Actions also builds the same unsigned artifact for every push and pull request. Official website releases will be code-signed only through the documented release process.

## Microsoft Store development channel

Store packaging preparation is documented in [docs/store-deployment.md](docs/store-deployment.md).
This release uses version 2.0.1 (Microsoft Store package 2.0.1.0).
Store builds use Microsoft Store-managed updates and disable the GitHub updater.
The features and update behavior described above otherwise refer to the standalone edition.

## Privacy and network behavior

Netping Pro has no telemetry, advertising, analytics, account system, or cloud backend. ICMP traffic is initiated only after the user enters a target and starts a monitor. Standalone update checks use GitHub Releases on every launch and when requested manually; they never include monitored addresses or ping history. See [PRIVACY.md](PRIVACY.md) for details.

## Support

Report ordinary issues at [GitHub Issues](https://github.com/ishubhamkasar/PulsePing/issues). The repository URL remains unchanged during the Netping Pro transition.

## Security

Please report security issues using the process in [SECURITY.md](SECURITY.md). Do not publish exploitable details in a public issue.

## Code signing policy

Netping Pro is applying for **free code signing provided by SignPath.io, certificate by SignPath Foundation**. Approval is pending, so the current downloadable Windows binary remains explicitly marked as unsigned. Every future signing request must originate from the public GitHub Actions build and receive manual approval. See the complete [code signing policy](CODE_SIGNING_POLICY.md).

## Contributing

Contributions are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## License

Netping Pro is free and open-source software licensed under the [GNU General Public License v3.0](LICENSE).

Copyright (c) 2026 Shubham Kasar.

## User guide

The [Netping Pro user guide](output/pdf/Netping-Pro-User-Guide.pdf) covers the current development preview. When user-facing features or controls change, update the revision and relevant sections in [the editable guide source](docs/build_netping_user_guide.py), then regenerate the PDF with Python and ReportLab.

```powershell
python docs/build_netping_user_guide.py
```
