# Netping Pro 3.1.0.0 Microsoft Store listing

Update for the existing Netping Pro product, Store ID 9MWSJ6ZDCNR6, package ShubhamKasar.PulsePing. Submission 4 (2.0.1, 11 December 2026) is the last submission recorded here. Package: NetPing_3.1.0.0_x64.msix, built by scripts/Build-Store.ps1. Screenshots and trailer: store-screenshots-2026-12/, captured from this build at 1920x1080.

## Product name

Netping Pro

## Short description

Monitor selected hosts from one Windows dashboard. Track ping latency and packet loss, see when a host goes up or down, save reusable host sets, and follow traceroute hops on an animated route map.

## Description

Netping Pro is a Windows network monitoring utility for checking selected hosts over time. Enter a hostname or IP address, start a ping, and watch each monitor report reachability, response time, and packet loss. Use it to keep an eye on a router, server, lab device, or other endpoint you already know.

Build a dashboard that fits the way you work. Arrange monitors in a grid or a single side-by-side row, pop a monitor into its own window, and pause or resume hosts individually or together. Set the ping interval and timeout per host. Each host card shows min, avg, max and jitter, uptime and connection quality over a live gradient latency graph, and the Ping Log streams every reply. Choose the Modern, Classic or Native style, in light or dark, and switch theme in one click from the toolbar. The Columns picker previews every layout before you choose.

Review recent status changes in the app or watch up to four dismissible notifications above the Windows taskbar, with additional notifications queued. Each host's DOWN notification requires two consecutive failed pings; UP requires two consecutive successful pings. Set a separate outage alert threshold based on consecutive failed probes. For optional outage email, configure your own STARTTLS SMTP relay and recipient. If you need a record of individual probes, save a local JSON Lines log.

Use aliases for frequently monitored addresses and favorite sets for groups you want to reuse. Import a Netping Pro host list or extract IP addresses locally from a Word document, Excel workbook, or text file. Export your host list in Excel, text, or Netping Pro JSON format. JSON preserves monitor settings for reimport.

When you need to investigate a path, open Traceroute. The animated route map follows the network hop order with numbered stops, reply times, dashed timeout links, and a destination marker. Full hop output remains available below the map. Traceroute is cancellable.

Netping Pro requires no account and includes no advertising, analytics, or telemetry. Probe results and file imports are processed locally. Email alerts are optional and send the monitored address to the relay and recipient you configure.

## What's new in this version

- New Modern style, based on the Netping Pro website, with Classic and Native styles to choose from and a one-click light/dark theme button in the toolbar.
- Smoother 60 fps animations and glowing gradient latency graphs.
- Richer host cards: min, avg, max and jitter, uptime, connection quality, and details when you hover the graph.
- Ping Log with live replies, which also travels with a host when you pop it out into its own window.
- Settings for the ping interval, style and theme.
- Columns picker shown as an icon, with live previews of each layout on hover.
- Opens at a size that shows everything at once, plus many fixes and polish.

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
- Choose Modern, Classic or Native style, in light or dark, with one-click theme switching.
- Preview and pick 1 to 4 columns or a single row from the Columns picker.
- Follow every reply in the live Ping Log, also in popped-out windows.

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
- At submission 4 the linked public page still used the PulsePing name and omitted optional SMTP alerts; check that it shows the repository's current PRIVACY.md wording.
- Preserve the verified product website already on the listing unless an approved replacement is available.

## Screenshot captions

Ten 1920x1080 screenshots from store-screenshots-2026-12/, in this order (same text as captions.txt):

1. Watch up to six hosts live, with latency, jitter and loss at a glance.
2. A dark theme that is easy on the eyes, day or night.
3. Hover any point on the graph to see the exact time and latency.
4. Pop any host into its own window; its ping log goes with it.
5. Know the moment a host goes down or comes back.
6. Visual traceroute shows every hop and where delay is added.
7. Choose Modern, Classic or Native style, in light or dark.
8. Classic style, with a Columns picker that previews every layout.
9. Native style: response list and latency strip, like the command line but clearer.
10. Private by design: only the hosts you add, no tracking.

Trailer: netping-pro-trailer.mp4 (1080p H.264, silent) with trailer-thumbnail.png.

## Certification notes

Netping Pro is a self-contained WinForms desktop app. Its existing runFullTrust capability supports the Win32 interface and local networking tools. Traceroute launches the Windows tracert executable for one user-selected destination with bounded hop and wait settings. Microsoft Store manages updates for this edition.

To smoke-test the app, enter 127.0.0.1 in a monitor and select Ping. Open Traceroute and run the same address for a one-hop trace. SMTP alerts are optional, require STARTTLS, and should be tested only with a relay and recipient authorized for testing.

## Draft settings and assets to verify in Partner Center

Preserve the existing package family and app ID. Verify the actual locale, category, language list, age rating, pricing, markets, website, and publishing options against the existing listing. Replace all existing screenshots with the ten above, in order, and add the trailer with its thumbnail. The x64 manifest minimum is Windows 10 build 17763.
