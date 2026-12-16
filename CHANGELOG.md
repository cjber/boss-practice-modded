# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Changed

- Reworded the in-game menu text and mod description to read more plainly.
- Set the mod version to `1.0.0` so releases tag as `vX.Y.Z`.

## [1.0.0] - 2026-12-16

### Added

- Boss Practice menu on P listing every loaded vanilla and modded boss, with search, source mod filter and live active boss status.
- Phase presets (100%, under 50%, under 25%, under 10%) to spawn a boss at a starting phase and jump the active boss between phases.
- Automatic modded boss discovery from loaded NPC types, with the source mod shown in the detail panel.
- `/practice` chat commands: `list [mod]`, `<boss> [health%] [phase <1-4>]`, `phase <1-4>` and `clear`.
- Practice bosses drop no loot, run no modded OnKill hooks and set no boss-defeat world flags.
- Multiplayer request packets for spawn, jump and clear, plus active boss state sync.
