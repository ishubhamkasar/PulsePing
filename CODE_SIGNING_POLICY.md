# Code Signing Policy

## Purpose

This policy defines how official NetPing binaries are built, reviewed, approved, and signed. NetPing is applying for **free code signing provided by SignPath.io, certificate by SignPath Foundation**. Project acceptance is pending; until then, all published Windows binaries are explicitly identified as unsigned.

## Source and licensing

- Official releases must be reproducibly derived from this public source repository.
- The project is licensed under the GNU General Public License v3.0.
- Proprietary or unpublished production source components are not permitted.
- Generated build folders, recovered artifacts, certificates, private keys, and local secrets are excluded from the repository.

## Build process

- CI builds run on GitHub-hosted Windows runners.
- The workflow restores the declared .NET SDK and publishes the checked-in project source.
- The resulting standalone executable is initially treated as unsigned.
- Only CI artifacts produced from the protected default branch or an approved release tag may enter the signing process.

## Team roles, review, and approval

- Authors and committers: [Shubham Kasar](https://github.com/ishubhamkasar).
- Reviewers: [Shubham Kasar](https://github.com/ishubhamkasar).
- Signing approvers: [Shubham Kasar](https://github.com/ishubhamkasar).
- A signing request requires a successful CI build and manual approval.
- The approver verifies the source revision, workflow result, artifact name, and intended version before signing.
- Signing is denied for unreviewed forks, local binaries, failed builds, or artifacts not traceable to a repository revision.

## Privacy and external communication

NetPing has no telemetry, analytics, advertising, account system, silent update agent, or maintainer-controlled backend. It sends ICMP echo requests only to targets explicitly selected by the user after monitoring starts. The standalone edition checks the official GitHub Releases API on launch or on a manual request, sending its installed version but never monitored targets, ping history or imported host data. Downloads require user approval and are checked against GitHub's SHA-256 digest. Installation requires separate confirmation and repeats identity, version and checksum checks. Replacement retains the original until the exact replacement process acknowledges a responsive main window through a current-user-only named pipe. Early exit, timeout or launch failure triggers safe recovery; an unrecoverable lock retains the backup and reports its location. Checksum verification is not code signing.

The Microsoft Store edition disables GitHub update checks, downloads and executable self-replacement; Microsoft Store manages updates. Neither edition scans IP ranges or discovers devices.

## Key protection

Production signing keys remain under the signing service's control and are never stored in this repository, GitHub secrets or build artifacts. Explicitly approved local development tests may use a short-lived self-signed certificate for isolated test copies. Its temporary private key is deleted after signing, and its trust entry is removed after testing. These copies must never be uploaded as official releases.

## Release identification

Official releases are identified by a versioned Git tag and accompanied by release notes and a SHA-256 checksum. The website must distinguish signed official releases from unsigned CI artifacts.

## Incident response

If a signing or supply-chain compromise is suspected, signing is paused, affected releases are removed from distribution, the signing provider is notified, and users are informed through the repository's security advisory and release channels.
