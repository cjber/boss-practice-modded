# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.4.0] - 2026-12-30

### Added

- Machine translations for French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish.

## [1.3.2] - 2026-12-23

### Fixed

- Killing a practice boss no longer unlocks vanilla achievements or counts as a Bestiary or banner kill.
- Split worms and adds spawned by boss projectiles stay part of the practice fight, so they give no loot or kill credit.
- Escape closes the practice menu without opening the inventory.

## [1.3.1] - 2026-12-21

### Changed

- Gallery screenshots show the full ground and settings background in daylight.

### Fixed

- Phase presets set starting health and let the boss control its phase changes, with matching start and jump wording.
- Records in the panel and chat use count-neutral labels.

## [1.3.0] - 2026-12-18

### Added

- Practice Beacon: craft it at a work bench, right-click it to respawn beside it and build a three-row platform arena with campfires and heart lanterns. Mining it removes the arena.

### Changed

- The mod configuration headers read Practice Settings and Your Practice Settings instead of repeating the mod name.
- New icon drawn from the beacon, and a new arena capture leads the gallery.

## [1.2.0] - 2026-12-18

### Added

- Attempt tracker: every fight is timed, and the mod keeps your attempts, last result and best clear time for each boss and starting phase, saved in your character. The active boss panel and boss details show them.
- Chat lines on each clear and death, with a client config toggle.
- `/practice records [boss]` and `/practice resetrecords [boss]`.

### Changed

- Bosses made of several parts are one menu entry and one fight. The Twins spawn as both eyes, and phase presets and jumps act on the whole encounter's health. A jump starts a new attempt from the chosen phase.
- Bosses with no phases, such as the Eater of Worlds, offer full health only and say why.
- The Wall of Flesh only spawns in the Underworld and says so elsewhere.
- Spawned minions, parts and event bosses drop no loot and set no flags, and are removed when the fight ends.
- New pixel icon and new screenshots from vanilla bosses.

### Fixed

- Button labels are centred instead of sitting at the top edge.

## [1.1.0] - 2026-12-17

### Added

- Auto respawn option in Mod Configs: restart the same boss at the same phase after you or the boss die, with a configurable delay. The active boss panel shows the pending attempt and its starting health.
- Clear other enemies option in Mod Configs: remove hostile enemies when spawning or despawning a practice boss, keeping town NPCs, critters and target dummies.
- Multiplayer state sync now carries the pending respawn and its preset, and spawned bosses target the player who requested them from their first tick.

### Changed

- Out-of-range health percents from commands or clients are clamped before spawning or jumping.
- Leaving or reloading a world clears the active practice boss and any pending respawn.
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
