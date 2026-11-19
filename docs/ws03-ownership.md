# WS03 host ownership and window synchronization

Baseline: WS02 0ddbc11a34c80fb6ec03f4da886f4fd477753514, verified clean with
39 passing default tests. Work branch: codex/pulseping-1.0.5-ws03. Product version
remains 1.0.4; no publishing workflow, updater, dependency or privacy changes.

## Architecture and lifecycle

HostRegistry is the authoritative ordered collection of all live monitors. Each
entry has a generated Guid identity, its existing MonitorCard (and therefore the
same WS02 MonitorSession), and an optional DetachedMonitorWindow. Duplicate targets
are distinct entries. IDs are lifetime identities, not persisted host-file fields.
Registry access and view transitions require the owning UI thread.

MainForm's _cards is now a docked-only projection for layout, never an ownership
collection. Detach moves the existing control without touching monitoring state.
Reattach clears window callbacks and restores the card to the dashboard in stable
registry order. Close cancellation leaves the detached view intact. Direct popup
disposal also reattaches before its children can be disposed. Pinning and window
appearance use the existing controls and sizes.

The existing minimum-two-host removal convention is now based on total owned hosts,
independent of docking: with two or fewer, Remove clears the selected monitor and
retains its identity; with more, it unregisters and disposes that host and its popup.
This corrects location-dependent removal behavior. Direct card disposal unregisters
it defensively. Successful host-list replacement disposes all previous ownership,
including pop-outs, before adding the new list; it no longer leaves detached orphan
hosts. Import JSON validation, Take(64), null-entry handling and layout policy are
otherwise unchanged and remain WS04 work.

Shutdown and removal clear return/title-bar callbacks, unsubscribe card events,
remove registry ownership first, then dispose windows/cards. No reattachment occurs
during shutdown. No independent timer or ping engine was introduced. WS02 production
MonitoringSession.cs and MonitoringAdapters.cs are unchanged.

## Export and themes

Export enumerates the registry in stable order, excludes blank addresses as before,
and serializes the unchanged HostDefinition schema: Address, IntervalSeconds,
TimeoutMs, Paused. Docked/detached hosts and duplicate targets are exported exactly
once per entry. Detach state and internal IDs are not added to JSON.

MainForm._theme remains authoritative. Applying a theme updates every registered
card using its existing SetTheme repaint path, plus each popup background, native
title-bar colors and invalidation. Newly opened windows read the current theme;
reattached controls are refreshed from it. There is no global theme event subscription
that can retain closed windows. Return and title-bar callbacks are cleared on close,
removal and shutdown.

## Validation

Commands remain in development.md. SDK 10.0.404 and the existing process-local
Milestone 1 helper were used. Local logs are ignored under artifacts/ws03.

| Check | Result |
| --- | --- |
| Original updater checks | 10 scenarios / 7 PASS groups; unchanged |
| Default suite | 61 PASS, 0 FAIL, 0 SKIP |
| Composition | WS02's 39 + repaired D04/D05 + 20 new H cases |
| Original defects | 5 PASS, 3 FAIL, 0 SKIP; genuine exit 1 |
| Restore / Release build | PASS; zero compiler warnings/errors |
| Original standalone publish | PASS; prior WS02 outputs preserved |
| Executable | PulsePing1.0.exe, FileVersion 1.0.4.0, x64 PE 0x8664 |
| Size | 116299918 bytes |

Precheckpoint ProductVersion includes parent 0ddbc11; the executable was built from
the WS03 working tree before its checkpoint commit. SHA-256:
A64641BEE2C42A23CA6491E971F332CE59C1193E51D51A1E1D08DC9B6A45C9AD.

H01–H20 exercise actual production registry, MainForm transitions, exports, themes
and WS02 sessions. Coverage includes repeated cycles, same-target identities, mixed
exports and roundtrip settings, rapid themes, cancellation of close, direct disposal,
all-detached reverse reattachment, pending completion during movement/removal/shutdown,
invalid JSON preserving detached ownership, and rejection of cross-thread view changes.
Synthetic transport sends no traffic. Form/dialog aliases suppress display and use
local fixture files; these tests are not proof of native painting or OS window focus.

| Original defect | Result |
| --- | --- |
| D01 late reply after pause | PASS |
| D02 late reply after clear | PASS |
| D03 late reply after replacement | PASS |
| D04 detached export | PASS |
| D05 detached theme | PASS |
| D06 silent truncation | FAIL: 65 input, 64 imported, no warnings |
| D07 null entry | FAIL: originals replaced, no error |
| D08 board overflow | FAIL: 64 cards, 58 clipped, AutoScroll false |

## Desktop evidence and blocker

The new native executable launched and displayed its two-card dashboard. The menu
and Import dialog opened. The computer-use helper then failed to activate the
captured window; refreshing the window binding and retrying activation produced
the same error: "failed to activate captured window". UI input stopped at that point.
The attempted fixture contains only localhost, localhost and 127.0.0.1, but import
was not completed. The smoke-test application was left open at its import dialog.

The following native WS03 scenarios are NOT RUN: concurrent loopback/duplicate-target
monitoring; mixed docked/detached export; theme switching and visual repaint; pin,
reattach and close sequences; remove/clear; exit with detached windows. They require
manual completion or a working desktop helper. Headless H tests substantiate logical
behavior only; earlier WS02 desktop observations do not establish WS03 visual success.
No external ICMP targets or live updater installation was used.

## Remaining work and WS04 recommendation

Native desktop acceptance, DPI/title-bar appearance and long-duration window cycling
remain unverified for WS03. The registry intentionally retains the existing control
and session together; it is a small ownership boundary rather than a UI-independent
host model. Registry operations are confined to the UI thread.

WS04 should parse and validate the complete host file before changing the registry,
reject null/invalid entries with a clear message, and make the supported limit explicit
without silent truncation. Preserve existing ownership if validation fails. Test
malformed/oversized files, boundary counts, duplicate targets and detached replacement.
Then make every accepted dashboard host reachable with scrolling and keyboard/DPI
coverage, while retaining session identity. Do not mix updater-health work (WS05)
into those changes. No WS04 implementation is included.
