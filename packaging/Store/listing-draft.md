# PulsePing listing draft — not approved for public submission

Current status (2026-11-21): English listing saved Complete with the description,
short description, feature and two genuine desktop screenshots. Approved logo and
abstract hero are uploaded. Privacy/support are public and saved in Properties;
the corrected privacy policy is published. See `docs/store-candidate-1.0.5.md` for
current evidence and blockers. The older planning notes below are historical and
must not override that report. Certification has not been submitted.

Product name: PulsePing
Publisher (verified): Shubham Kasar
Brand: KasarX
Proposed category: Utilities & tools (confirm available choice in Partner Center).
Language: English (United States).
Architecture: x64. Windows 10 build 17763+ manifest floor / Windows 11;
release support matrix and native compatibility acceptance remain pending.

## Description

PulsePing is a native Windows utility for monitoring the reachability, latency and
packet loss of hosts you specify. Enter a hostname or IP address, start a monitor,
and follow its recent replies and statistics in one dashboard.

Pause and resume individual monitors, adjust their timing, or open a monitor in a
separate window. Light and dark themes let you choose the presentation that suits
your workspace. Host lists can be imported and exported as local files.

PulsePing uses ICMP echo requests. A target or firewall may block ICMP even when
other services are working. It does not scan subnets, discover devices or provide
cloud monitoring. Updates to this edition are managed by Microsoft Store.

## Feature highlights

- Monitor multiple explicitly entered hostnames or IP addresses.
- View recent latency, average response time and packet loss.
- Pause/resume monitors and adjust interval and timeout settings.
- Use detached monitoring windows with an optional always-on-top setting.
- Import/export host lists and switch between light/dark themes.

## Development release notes (1.0.4.0 package)

Initial Microsoft Store packaging candidate. Adds Store-managed update isolation
while retaining the existing monitoring interface. Based on the WS03 development
checkpoint. Import-validation and dashboard-overflow defects remain release
blockers. Replace these development notes with approved release notes after UAT;
do not describe this candidate as a finished 1.0.5 release.

## Certification notes draft

PulsePing is a .NET 10 WinForms desktop application requiring runFullTrust for its
existing Win32 UI and System.Net.NetworkInformation.Ping ICMP monitoring. It runs
as the invoking user; no administrator rights, account or backend are required.
The runtime is included. Enter 127.0.0.1 and click Ping for a local smoke test, then
verify pause/resume, theme switching, detached windows and local host-file export.
Store builds disable the GitHub updater and executable self-replacement.
Certification must wait for the validation checklist in docs/store-deployment.md.

## Owner inputs and artwork

Privacy policy: repository PRIVACY.md has Store-specific wording locally, but no
updated public URL has been verified or published by this workstream. Owner must
approve a stable public URL. Do not silently use an inaccessible/private repo URL.
Support website/contact: owner must confirm a stable public endpoint; no invented
email, address or legal details.
Age ratings: owner must complete/approve the IARC questionnaire; no assigned age
rating is claimed. Any legal declaration stays with the owner.

Package logos: Assets/StoreLogo.png (50x50), Square44x44Logo.png (44x44),
Square150x150Logo.png (150x150), derived from the repository icon.
Store listing logo and optional promotional artwork still need final visual review
against current Partner Center fields (package logos are not all listing artwork).
Real native screenshot evidence is under artifacts/store-evidence/native-dark.png.
It shows the development payload, not an installed package, and includes an overlay
at the screen edge; recapture clean screenshots from the stabilized installed app.
Desktop listing PNGs must be at least 1366x768 and under 50 MB; Microsoft recommends
at least four screenshots. Suggested captions: dashboard monitoring; paused host;
detached monitor; monitor settings. Do not fabricate UI or hide known defects.
