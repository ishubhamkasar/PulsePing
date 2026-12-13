# Netping Pro 2.0.1 Microsoft Store listing

Submitted 11 December 2026 in submission 4. The live draft's What's new field was replaced with the notification-fix notes: at most four visible notifications, queued overflow, DOWN after two consecutive failures and UP after two consecutive successes per host. Existing product description and assets were retained.

Use these fields for the existing Netping Pro product, Store ID 9MWSJ6ZDCNR6. The latest 2.0 development build is the source of the copy below. Publish this copy only with a package that includes the animated route map and the current dashboard changes.

## Product name

Netping Pro

## Short description

Monitor selected hosts from one Windows dashboard. Track ping latency and packet loss, see when a host goes up or down, save reusable host sets, and follow traceroute hops on an animated route map.

## Description

Netping Pro is a Windows network monitoring utility for checking selected hosts over time. Enter a hostname or IP address, start a ping, and watch each monitor report reachability, response time, and packet loss. Use it to keep an eye on a router, server, lab device, or other endpoint you already know.

Build a dashboard that fits the way you work. Arrange monitors in a grid or a single side-by-side row, pop a monitor into its own window, and pause or resume hosts individually or together. Set the ping interval and timeout per host. Wider panes show reply timestamps and a scrolling latency graph, with gaps where probes time out. Light and dark themes are available.

Review recent status changes in the app or watch up to four dismissible notifications above the Windows taskbar, with additional notifications queued. Each host's DOWN notification requires two consecutive failed pings; UP requires two consecutive successful pings. Set a separate outage alert threshold based on consecutive failed probes. For optional outage email, configure your own STARTTLS SMTP relay and recipient. If you need a record of individual probes, save a local JSON Lines log.

Use aliases for frequently monitored addresses and favorite sets for groups you want to reuse. Import a Netping Pro host list or extract IP addresses locally from a Word document, Excel workbook, or text file. Export your host list in Excel, text, or Netping Pro JSON format. JSON preserves monitor settings for reimport.

When you need to investigate a path, open Traceroute. The animated route map follows the network hop order with numbered stops, reply times, dashed timeout links, and a destination marker. Full hop output remains available below the map. Traceroute is cancellable.

Netping Pro requires no account and includes no advertising, analytics, or telemetry. Probe results and file imports are processed locally. Email alerts are optional and send the monitored address to the relay and recipient you configure.

## What's new in this version

- Limited visible desktop notifications to four and confirmed DOWN/UP changes after two consecutive results per host.
- Reworked the compact dashboard with grid and single-row layouts, responsive host panes, and bulk start or pause with F5.
- Added live latency curves, space-aware timestamps, darker status colors, and a row animation that follows each host's ping interval.
- Added session status history, stacked desktop status notifications, and configurable outage thresholds with optional SMTP email.
- Added local JSON Lines probe logs, host aliases, and reusable favorite sets.
- Added IP address extraction from Word, Excel, and text files, plus Excel, text, and JSON host exports.
- Added cancellable traceroute with an animated hop map, latency labels, timeout markers, and full text output.

## Product features

- Monitor selected hosts for ICMP reachability, latency, and packet loss.
- Configure the ping interval and timeout for each monitor.
- Arrange monitors in a grid, in one row, or in independent windows.
- Track latency over time and review recent host status changes.
- See stacked desktop status notifications and configure optional outage email.
- Save local probe logs, host aliases, and reusable favorite sets.
- Import IP addresses from Word, Excel, and text files.
- Export host lists as Excel, text, or Netping Pro JSON.
- Follow each hop on an animated traceroute map with timeout indicators.
- Switch between light and dark themes.

## Keywords

- ping monitor
- network monitoring
- ICMP ping
- traceroute
- packet loss
- latency monitor
- uptime alerts

## Additional system requirements

- Network access to the selected hosts for remote monitoring and traceroute.
- Optional outage email requires access to a STARTTLS SMTP relay.

## Developer and copyright

Developed by: Shubham Kasar

Copyright: Copyright (c) 2026 Shubham Kasar.

## Support and privacy

- Support URL: https://github.com/ishubhamkasar/PulsePing/issues
- Privacy policy URL: https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md
- The linked public page still uses the PulsePing name and omits optional SMTP alerts. The updated wording is available in the repository's PRIVACY.md. Publish that wording before submission.
- Preserve the verified product website already on the listing unless an approved replacement is available.

## Screenshot captions

Use screenshots captured from the exact candidate package. Use public example hosts and avoid showing private infrastructure or email settings.

1. Monitor multiple hosts side by side with live latency and packet loss.
2. Follow network hops and timeouts on the animated Traceroute map.
3. Review host status history and see stacked desktop notifications.
4. Organize monitoring targets with aliases and favorite sets.

## Certification notes

Netping Pro is a self-contained WinForms desktop app. Its existing runFullTrust capability supports the Win32 interface and local networking tools. Traceroute launches the Windows tracert executable for one user-selected destination with bounded hop and wait settings. Microsoft Store manages updates for this edition.

To smoke-test the app, enter 127.0.0.1 in a monitor and select Ping. Open Traceroute and run the same address for a one-hop trace. The local Windows 11 test package also completed a public trace to 8.8.8.8 in 11 hops. SMTP alerts are optional, require STARTTLS, and should be tested only with a relay and recipient authorized for testing.

## Draft settings and assets to verify in Partner Center

Preserve the existing package family and app ID. Verify the actual locale, category, language list, age rating, pricing, markets, website, and publishing options against the existing listing. Update assets from the current candidate and retain applicable existing license terms. The x64 manifest minimum is Windows 10 build 17763. Leave the Store's device compatibility settings aligned with the package and hands-on test evidence.

The earlier x64 candidate passed WACK with one optional Blocked executables advisory. Run WACK again on the final Store-identity package containing the updated Traceroute map before recording a result for that package.
