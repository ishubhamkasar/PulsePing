# WS02 monitoring design

## Boundaries recorded before implementation

Baseline: WS01 `74c24d1`; original updater checks and all 13 default checks pass.
The existing MonitorCard owns a WinForms ping timer, an async `_probing` flag,
target/status, counters and bounded histories. Completion awaits normally return
to the WinForms context, but only check IsDisposed, so lifecycle changes during
await contaminate status, history and animations. Resetting a shared busy flag
also cannot safely distinguish an older request from a newer session.

Introduce a small owner-thread-confined MonitorSession with an injected
IPingTransport, cadence scheduler and clock. Native transport retains .NET Ping;
the scheduler retains the WinForms timer. MonitorSession owns generation,
per-request cancellation/identity, target/state and statistics. MonitorCard owns
controls, drawing and animation only and consumes synchronous state notifications
on the same UI thread. No window registry, host-file policy or updater changes.

Every lifecycle mutation and final result acceptance is serialized on the owning
thread. ProbeAsync captures its synchronization context; transport work can run
elsewhere, but validation, mutation and notification occur only after returning
to that context. Calls from a foreign thread fail explicitly. Generation checks
protect even a transport that ignores cancellation. Old finally blocks can only
release their own request slot, never a newer generation's slot.

Pause/stop, clear, target replacement, explicit start/restart and disposal
invalidate the generation. Pause retains completed statistics; resume retains
them too. Changed target, clear, explicit new statistics session and loading a
host definition reset statistics. Re-pressing Ping on the same target preserves
completed history (existing UI behavior) but invalidates its pending request.
Repeated Resume while already active is idempotent. A live timeout/error counts
once as loss; invalidated/cancelled work counts nothing. Successful latency keeps
the existing minimum 1ms; average uses the last 60 samples' successful replies,
packet loss uses all completed attempts in the statistics session; event history
remains bounded at 50. Settings keep 1–60s intervals and 100–5000ms timeouts.

Tests will use the real MonitorSession through injected controlled transport,
scheduler and clock, replacing WS01's Ping source aliases. D01–D03 enter the
default suite while all eight original cases remain independently runnable.
Native UI smoke observations are recorded separately from deterministic races.

## Implemented boundaries and scheduling

MonitorSession and MonitorStatistics are in MonitoringSession.cs; native Ping and
WinForms timer adapters are in MonitoringAdapters.cs. MonitorCard delegates lifecycle
and statistics but retains rendering, controls and animation. MainForm explicitly
disposes each card on application close, including detached cards, and unregisters
the close handler when a card is disposed. This does not change host ownership/export.

There is one current request slot per monitor. Timer ticks while occupied do nothing.
A lifecycle transition cancels and abandons that slot, permitting the new generation
to proceed. An old native operation may briefly drain concurrently; its result and
finally block cannot mutate the new generation. No timer creates uncontrolled overlap.
Transport exceptions become failed samples only if still current. Cancellation never
counts as a sample. Native Ping remains responsible for the configured timeout.

All normal callbacks return to the WinForms synchronization context before final
validation and mutation. Owner-thread checks reject unsupported cross-thread calls.
Only an accepted result advances the response animation timestamp. Clear and target
replacement reset it. No new dependency, telemetry, backend, scanning, settings schema,
release metadata or updater behavior is introduced.

## WS02 validation checkpoint

Environment: Windows x64, SDK 10.0.404, PowerShell 7.6.9, existing process-local
Milestone 1 development helper. SDK policy is unchanged. Commands are documented
in development.md. Logs and preserved prior publish outputs remain ignored under
artifacts/ws02; no workstation paths or binaries are committed.

- Original updater checks: 10 scenarios in 7 PASS groups, unchanged.
- Default suite: 39 PASS, 0 FAIL, 0 SKIP (13 baseline + 3 repaired + 23 new).
- Original defect suite: 8 total, 3 PASS, 5 FAIL, 0 SKIP; exits 1 honestly.
- Restore, Release build and original Build-Release.ps1: successful; build reports
  zero warnings and zero errors.
- Standalone PulsePing1.0.exe: x64 PE machine 0x8664, 116295822 bytes,
  FileVersion 1.0.4.0. Precheckpoint ProductVersion includes the WS01 parent SHA;
  this is a build from the reviewed WS02 working tree, not an unchanged WS01 binary.
- SHA-256: BD66505458D6261A6A9D79EBB2E058B4B00249AB3C5411F9E46752EB520CC9A1.

| Original case | WS02 result and evidence |
| --- | --- |
| D01 late response after pause | PASS: paused state and statistics unchanged |
| D02 late response after clear | PASS: empty session stays empty |
| D03 late response after replacement | PASS: old reply excluded from new session |
| D04 detached export | FAIL: expected 2 hosts, exported 1 |
| D05 detached theme | FAIL: detached card remains Light after Dark |
| D06 import truncation | FAIL: 65 input, 64 imported, zero warnings |
| D07 null entry import | FAIL: original cards replaced, zero errors |
| D08 board overflow | FAIL: 64 cards, 58 clipped, AutoScroll false |

### Actual desktop observations

Using the newly published native executable and the computer-use skill:

- Startup/dashboard responsive; localhost and 127.0.0.1 simultaneously Online,
  showing 1ms average, 0% loss and 1s intervals.
- Two pause/resume cycles retained history; the other monitor kept updating.
- Detach, pin (button changed to Unpin), and close-to-reattach succeeded while
  monitoring continued.
- Replacing localhost with ::1 reset history and became Online.
- Clear returned the first monitor to its blank state while the other kept running.
- Closing the main application while the second monitor was active and detached
  closed all PulsePing windows; no error dialog was observed.

Loopback responses were too fast to establish pending-request timing visually.
Replacement/clear/shutdown at a proven in-flight instant were NOT established by
these desktop observations. Deterministic tests cover stale responses, queued UI
completion, cancellation, disposal and out-of-order results instead. No external
network targets, live updater installation or executable replacement were tested.

### Limits and next workstream

The headless runner uses real engine and card code but substitutes forms/dialogs;
it is not native window end-to-end coverage. Shutdown with genuinely slow native
ICMP, long-duration soak, varied DPI and network-adapter failure remain future
manual/integration checks. The engine requires an owner-thread synchronization
context; it is deliberately not a freely concurrent service. A transport that never
completes may retain its abandoned request until process exit; native transport
uses timeout/cancellation, and correctness never depends on successful cancellation.
Updater restart-health is still source-inspection-only, reserved for WS05.

WS03 should introduce a single host/session registry independent of docked controls,
with explicit attach/detach/reattach/dispose ownership. Export and theme propagation
must enumerate that registry exactly once per host. Keep monitoring sessions alive
across view moves, retain UI-thread ownership, and add deterministic D04/D05 repairs
plus native close/pin/reattach checks. Import policy/overflow remain WS04. No WS03
implementation is included here.
