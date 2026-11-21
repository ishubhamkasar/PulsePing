# NetPing Store listing draft

Candidate 1.0.5 / MSIX 1.0.5.0. Existing product 9MWSJ6ZDCNR6;
legal publisher Shubham Kasar; developer brand KasarX. NetPing is reserved for
this product, alongside the retained PulsePing reservation. Rebranding remains
in draft and must not be certified with open release blockers. See
../../docs/netping-rebrand-report.md for the latest package and validation status.

English (United States), Utilities & tools, x64 desktop. Free with no trial,
in-app purchases or subscriptions. Existing availability is all 240 available
markets. NetPing Pro is not implemented. The manifest minimum Windows build is
17763; this is not a claim that installed compatibility UAT has passed.
## Description

NetPing is a native Windows utility for monitoring the reachability, latency and
packet loss of hosts you specify. Enter a hostname or IP address, start a monitor,
and follow its recent replies and statistics in one dashboard.

Pause and resume individual monitors, adjust their timing, or open a monitor in a
separate window. Light and dark themes let you choose the presentation that suits
your workspace. Host lists can be imported and exported as local files.

NetPing uses ICMP echo requests. A target or firewall may block ICMP even when
other services are working. It does not scan subnets, discover devices or provide
cloud monitoring. Updates to this edition are managed by Microsoft Store.

## Feature highlights

- Monitor multiple explicitly entered hostnames or IP addresses.
- View recent latency, average response time and packet loss.
- Pause/resume monitors and adjust interval and timeout settings.
- Use detached monitoring windows with an optional always-on-top setting.
- Import/export host lists and switch between light/dark themes.

NetPing was previously known as PulsePing.

## Short description and keywords

NetPing: monitor host reachability, latency and packet loss in a native Windows dashboard.

Keywords: ping; network monitor; latency.

## Genuine screenshots

Four PNGs captured directly from the running rebranded Store payload:
netping-ten-hosts.png (1591x953), netping-light.png, netping-dark.png and
netping-about.png (each 1562x903). The ten-host capture shows ten active local
loopback test addresses, not ten external devices. These are actual application
captures; the payload is not an installed MSIX. Approved Store logo/hero remain.

## Certification notes

NetPing is a .NET 10 WinForms desktop application requiring runFullTrust for its
existing Win32 UI and ICMP monitoring. It runs as the invoking user without
administrator rights, an account or a backend. Runtime included. Enter 127.0.0.1
and click Ping for a local smoke test. Store builds disable GitHub update checks,
downloads and executable replacement. Complete installed UAT and WACK first.

## Public information

Privacy: https://github.com/ishubhamkasar/PulsePing/blob/main/PRIVACY.md
Support: https://github.com/ishubhamkasar/PulsePing/issues

Both URLs were verified publicly accessible during Store preparation. The public
policy already distinguishes Store-managed updates from standalone updates.
The local NetPing naming revision awaits repository integration. The owner
completed age ratings in Partner Center and cancelled the earlier certification;
the draft age-rating section is Complete. No new legal declaration was made here.
