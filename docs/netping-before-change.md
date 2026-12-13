# Before-change inventory — NetPing rebrand

Date: 2026-11-21. Baseline cc7710f; isolated branch codex/netping-rebrand.
Original worktrees preserved: PulsePing (d49a8ca, WS03, untracked App Logo),
PulsePing-Store (cc7710f, clean). No WS04+ branch exists locally; Updates & Recovery
and Testing & UAT chats contain no later implementation. Store checkpoint contains
D06–D08 fixes and 64 passing baseline checks; WS05 rollback remains unresolved.
Version at selected baseline: 1.0.5; retain it during this rebrand.

Store ID: 9MWSJ6ZDCNR6; identity ShubhamKasar.PulsePing;
publisher CN=DA2D5E2C-47F5-44E7-90C5-ADEE0DEC4FF5;
PFN ShubhamKasar.PulsePing_8m6m2qb7w4mwj.
Previous candidate SHA256 F15A3639E19915DE81D2F5308BA6A6B84797FA2898AD8EB1E62924277BB26FD1.
Partner Center unexpectedly now reports In certification with automatic publication;
owner direction requested before cancellation. No cancellation performed.

Persistence: hosts/settings/theme/history are in-memory. JSON exports are user-selected
files. Updater cache is LocalApplicationData/PulsePing/Updates; retain unchanged.
No application registry/settings persistence or standalone installer was found.
Package identity and old exported JSON shape must remain unchanged.
Old updater selects PulsePing*win-x64.exe and demands ProductName PulsePing Network Monitor.
A normal NetPing metadata build is incompatible with that old validator; a separate
compatibility asset is required for the first transition release, without editing old releases.

Website is owned by separate chats (01 - UI & UX Design and
04 - Software Product Pages & Downloads). Read-only inventory performed; provide
handoff, no concurrent edits or deployment. Existing /software/pulseping route retained.
