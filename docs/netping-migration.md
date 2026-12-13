# NetPing compatibility and release preparation

NetPing was previously known as PulsePing. The rebrand retains candidate version
1.0.5; no existing tag, published asset or repository URL is changed.

## Data and installation continuity

Host lists keep the same JSON schema: Address, IntervalSeconds, TimeoutMs and
Paused. Only the default export filename changes to netping-hosts.json. Imports
continue accepting existing valid files. Settings, themes and monitoring history
are in memory; no persistent profile migration is introduced. The standalone
cache remains `%LOCALAPPDATA%/PulsePing/Updates`. No rebrand operation deletes,
moves or overwrites existing settings or host files. Therefore there is no
migration to repeat, collide with newer data or partially roll back. Preserve
user-selected exports and the original executable before any actual upgrade test.

The Store Name, Publisher, Application Id and resulting PFN remain unchanged.
Display names and the executable change to NetPing. Installed upgrade/data,
shortcut and uninstall behavior still require a disposable Windows test environment.

## Controlled standalone transition

Older PulsePing updater clients require both a PulsePing-prefixed release asset
and the exact ProductName `PulsePing Network Monitor`. A renamed binary alone
would fail those checks. `Build-Release.ps1 -LegacyUpdateBridge` produces a
separate bridge executable with that legacy product resource and the NetPing UI.
The ordinary build has ProductName `NetPing Network Monitor`. Both use NetPing
assembly metadata and version 1.0.5; Store+bridge builds are rejected.

For the next approved higher-version release, stage exactly one
`NetPing-vVERSION-win-x64.exe` and one `PulsePing-vVERSION-win-x64.exe` bridge.
The new updater prefers the unique NetPing asset, rejects duplicate matches,
and accepts both product resources. Old clients see only the compatible bridge.
The installer replaces its existing executable path: an old PulsePing filename
is deliberately retained for existing shortcuts, avoiding a second executable.
New standalone downloads use NetPing.exe. Current 1.0.5 users will not receive a
same-version update; select a higher release version only through release approval.

Do not alter old release assets. Validate real old-to-bridge-to-current updates,
checksum failure, cancellation, restart failure, shortcuts and data preservation
before publication. The updated installer waits up to 30 seconds for a transaction-
specific readiness acknowledgement from the exact child PID over a current-user-
only named pipe. The app signals from its UI thread three seconds after Shown.
Failed startup stops that child before hash-checked recovery. Repeated recovery
is idempotent; changed targets and locked backups are preserved. The recovery
suite includes real child processes and a published WinForms replacement test.
This proves startup readiness, not immunity to later runtime failures. Older
published PulsePing helpers cannot be retroactively repaired: the first old-to-
bridge hop still needs controlled validation before a standalone public release.

Store builds disable all GitHub updater entry points and self-replacement.
Store updates must be validated using packages signed by an approved identity.
Subsequent local release validation was explicitly authorized by the owner, including a temporary development certificate in Local Machine Trusted People. See the current release-validation report for cleanup and test status.

## Repository and future editions

Keep https://github.com/ishubhamkasar/PulsePing and its Releases, PRIVACY.md and
Issues endpoints. A future repository rename needs a separate review of API
redirects, strict download URL validation, external download links and Store
privacy/support URLs; redirects alone are insufficient evidence for the updater.

NetPing remains free, with all existing features. NetPing Pro is not implemented
or reserved. Future options include a separately approved companion product or
an edition entitlement in this product; either needs independent licensing,
Store identity, upgrade/data and consumer-pricing design. No paid UI or limits
are introduced now.
