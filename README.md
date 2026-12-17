# Boss Practice Modded

A tModLoader mod for Terraria that spawns any loaded boss, vanilla or modded, at the phase or health you choose. Press P to open a searchable menu, pick a boss and a starting phase, then jump it to another phase while you fight.

[![CI](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/boss-practice-modded)](https://github.com/cjber/boss-practice-modded/releases)

![Boss Practice menu filtered to two bosses from a test mod, with Clockwork Warden selected at Phase 2 and spawned at 49% health](docs/screenshots/menu.png)

The Boss Practice menu with the filter set to a test mod. Clockwork Warden is selected at Phase 2, and the active boss panel shows 49% health.

## Install

Requires tModLoader for Terraria 1.4.4 and the .NET 8 SDK to build from source.

1. Clone this repository.
2. If tModLoader is not in the default Steam folder, set `TML_DIR` to your tModLoader install.
3. Run `scripts/gate.sh` to build `dist/boss-practice-modded.tmod`.
4. Copy `dist/boss-practice-modded.tmod` into your tModLoader `Mods` folder and enable Boss Practice Modded under Workshop > Manage Mods.

For multiplayer, enable the mod on the server and on every client.

## Quickstart

1. Enable Boss Practice Modded and enter a world.
2. Press P (rebindable in Settings > Controls) to open the boss menu.
3. Pick a boss from the list. Use the search box or the arrow buttons above the list to filter by mod.
4. Choose a starting phase and click Spawn boss. The active boss panel shows live health, phase-jump buttons and Despawn.
5. To jump a boss to a later phase, click a jump button: Phase 2 moves it under 50% health, Phase 3 under 25%, Final under 10%, and Phase 1 returns it to full health.
6. Open Settings > Mod Configs > Boss Practice Modded to enable respawning the same boss after an attempt and to clear other hostile enemies between attempts.

![Boss Practice menu after jumping Clockwork Warden to 9% health](docs/screenshots/phase-jump.png)

After clicking Final, the status line reports the jump and the active boss panel shows 9% health.

![Clockwork Warden spawned in the world above the player at 49% health](docs/screenshots/world-boss.png)

Clockwork Warden spawned above the player at 49% health, with the spawn message in chat.

Modded bosses have no shared phase API, so the phase presets use the health thresholds most Terraria bosses switch at. A spawned boss starts just under the chosen threshold so health-gated phase logic triggers on its first AI tick. For an exact starting percent, use the chat command.

![Searching the boss list for gear after filtering to a test mod](docs/screenshots/search.png)

Searching for "gear" after filtering to a test mod leaves Gear Golem, spawned at Phase 3 with 24% health.

### Chat commands

| Command | Effect |
| --- | --- |
| `/practice list [mod]` | List loaded bosses, optionally filtered by mod name. |
| `/practice <boss> [health%] [phase <1-4>]` | Spawn a named boss at an exact health percent or phase preset. |
| `/practice phase <1-4>` | Jump the active practice boss to a phase preset. |
| `/practice clear` | Despawn the active practice boss. |

## Features

| | |
| --- | --- |
| Every loaded boss | Builds the list from vanilla and all enabled mods' boss NPCs, including types counted as bosses without `NPC.boss`. |
| Search and mod filter | Type to match boss names or mod names, and cycle All bosses, Vanilla, and each loaded mod. |
| Spawn any boss | Spawns the selected boss at the first clear spot above you; spawning another replaces the active practice boss. |
| Phase selection | Choose Phase 1 (100%), Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%) before spawning. |
| Phase jumps | Move the active boss's health to any phase threshold while you fight it. |
| Auto respawn | Optionally clear the boss when you die and restart the same boss at the same phase after a configurable delay. The active boss panel shows the pending attempt. |
| Clear other enemies | Optionally remove hostile enemies when spawning or despawning a practice boss, keeping town NPCs, critters and target dummies. |
| `/practice` commands | List, spawn at a percent or phase, jump the active boss, or despawn from chat. |
| Clean practice | Practice bosses drop no loot, run no modded `OnKill` hooks, and set no boss-defeat world flags. |

## Compatibility and limits

- Works with tModLoader for Terraria 1.4.4. Modded bosses from Calamity, Thorium and other mods appear automatically when their mod is enabled and their NPC sets `NPC.boss = true` or `NPCID.Sets.ShouldBeCountedAsBoss`.
- Practice bosses are tracked server-side; modded `OnKill` hooks are skipped so practice does not count toward a mod's own boss progression. Modded bosses spawn with their target player already set, so AI that reads the target on spawn works from the first tick.
- Practice settings are server-side: the server's values apply to every player. The menu sends requests to the server in multiplayer and syncs the active boss, pending respawn and its preset, but multiplayer was not tested with a second client.
- Screenshots come from a headless tModLoader run with an isolated save and a scratch test mod containing two bosses (Clockwork Warden and Gear Golem). The test mod is not shipped with Boss Practice Modded.

## Development

```bash
dotnet run --project tests   # catalog, phase, health, lookup and command tests, no tModLoader needed
scripts/gate.sh              # format check, tests, then the mod build and package into dist/
scripts/smoke.sh             # headless server load, mod checks and shutdown after the gate
```

The mod build needs a local tModLoader install. Set `TML_DIR` if it is not in the default Steam folder. `scripts/gate.sh` fails when tModLoader is missing instead of skipping the mod build. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the load smoke, and uploads `dist/boss-practice-modded.tmod`.

A release is a signed `vX.Y.Z` tag on `main` matching `BossPracticeModded/build.txt`. `release.yml` builds with the pinned tModLoader and attaches the `.tmod` and the CHANGELOG notes to the GitHub release. Publish to the Steam Workshop from tModLoader's Mod Sources menu.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
