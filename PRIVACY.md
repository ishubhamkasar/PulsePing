# Privacy Policy

Effective date: December 2, 2026

Netping Pro is a local Windows network-monitoring application created and developed by Shubham Kasar.

## Data collection

Netping Pro contains no telemetry, analytics, advertising, user accounts, or cloud storage. Standalone-edition update checks expose ordinary connection metadata to GitHub as described below.

## Network communication

Netping Pro sends ICMP probes to the targets selected by the user when monitoring or traceroute starts. Traceroute shows replying hops, timeouts, and timing in a schematic route map. Windows may resolve a user-entered hostname through its configured DNS service. The route visualization is generated locally without a map or IP geolocation service.

Status history is kept in memory. Aliases and favorite host sets are saved locally in the current user's application data. Probe logging is optional and writes timestamps, target addresses and probe results to a file the user selects. Optional email alerts send the monitored address and outage notice to the SMTP relay and recipient configured by the user. Email settings and relay credentials are kept in memory for that session.

Netping Pro does not perform IP-range scanning, subnet discovery, address enumeration, or automatic network discovery.

## Update checks

The standalone edition checks the official GitHub Releases API in the background every time the application opens. It shows a popup only when a newer version is available; startup checks remain silent when the app is current or the service cannot be reached. Manual checks are also available through **Check for updates**.

The Microsoft Store edition disables Netping Pro's GitHub update checks, executable downloads and self-replacement. Microsoft Store manages updates through Windows. Microsoft Store and Windows processing is governed by their own policies.

In the standalone edition, an update request sends the installed Netping Pro version as part of its HTTPS user-agent and exposes ordinary connection metadata, such as the public IP address, to GitHub. It never includes monitored hostnames, IP addresses, ping history, imported host lists, or other application content. After the user approves a download, Netping Pro downloads the Windows executable from the official GitHub release and its asset-hosting service, showing progress inside the app. It verifies the release SHA-256 checksum before offering installation. Installation and restart require a separate user action.

## Host files and local data

Standalone update checks do not store preferences or check history. Approved standalone downloads and temporary installation files are stored under the user's local application-data folder in PulsePing/Updates. Cancelled or failed downloads are discarded. Installation uses a temporary backup of the existing executable and removes it only after the replacement confirms its main window is ready. If startup fails, it attempts to restore the original; if recovery cannot finish, the backup is retained and its location is shown. The readiness acknowledgement stays on the same computer; the temporary helper may remain in the update folder. Netping Pro reads only the host list, Word document, Excel workbook, or text file you select for import. Word, Excel, and text imports extract IP addresses locally. You choose where to save exported host lists and probe logs. A sync service configured on your computer may sync those folders according to its own settings.

## Operating-system behavior

Windows and the destination network may independently record ordinary network metadata such as source and destination addresses. That processing is controlled by those systems, not by Netping Pro.

## Changes

Material privacy changes will be documented in the repository and release notes.
