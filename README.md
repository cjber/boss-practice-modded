# Boss Practice Modded

<img src="media/icon-400.png" alt="Boss Practice Modded icon" width="120" align="right">

A tModLoader mod for Terraria players who want to practice any boss fight on demand, including bosses added by other mods. It opens a searchable menu of every loaded boss and spawns the one you pick at the phase you choose.

[![CI](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml)

![Boss Practice menu filtered to two bosses from a test mod, Clockwork Warden selected at Phase 2 with the spawned boss at 49% health](docs/screenshots/menu.png)

| Phase jump in the menu | The modded boss in the world |
| --- | --- |
| ![Active practice boss jumped to 9% health](docs/screenshots/phase-jump.png) | ![Clockwork Warden spawned in the world at 49% health](docs/screenshots/world-boss.png) |

![Searching the boss list for gear after filtering to a test mod](docs/screenshots/search.png)

## Features

| | |
| --- | --- |
| Every loaded boss | Builds the list from vanilla and all enabled mods' boss NPCs, including types counted as bosses without `NPC.boss`. |
| Search and mod filter | Type to match boss names or mod names, and cycle All bosses, Vanilla, and each loaded mod. |
| Spawn any boss | Spawns the selected boss at the first clear spot above you; spawning another replaces the active practice boss. |
| Phase selection | Choose Phase 1 (100%), Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%) before spawning. |
| Phase jumps | Move the active boss's health to any phase threshold while you fight it. |
| `/practice` commands | List, spawn at a percent or phase, jump the active boss, or despawn from chat. |
| Clean practice | Practice bosses drop no loot, run no modded `OnKill` hooks, and set no boss-defeat world flags. |

## Install

Requires tModLoader for Terraria 1.4.4.

- **From source:** clone this repo, install the .NET 8 SDK, then run `scripts/gate.sh`. It packages `dist/boss-practice-modded.tmod`; copy that file into your tModLoader `Mods` folder and enable **Boss Practice Modded** in Workshop > Manage Mods.
- **Multiplayer:** enable the mod on the server and every client.

## Quickstart

1. Enable the mod and enter a world.
2. Press **P** (rebindable in Settings > Controls) to open the boss menu.
3. Pick a boss from the list. Use the search box or the arrow buttons above the list to filter by mod.
4. Choose a starting phase and click **Spawn boss**. The active boss panel shows live health and phase-jump buttons plus **Despawn**.
5. To jump a boss to a later phase, click a jump button: Phase 2 moves it under 50% health, Phase 3 under 25%, Final under 10%.

Modded bosses have no shared phase API, so the phase presets use the health thresholds most Terraria bosses switch at. A spawned boss starts just under the chosen threshold so health-gated phase logic triggers on its first AI tick. For an exact starting percent, use the chat command.

### Chat commands

| Command | Effect |
| --- | --- |
| `/practice list [mod]` | List loaded bosses, optionally filtered by mod name. |
| `/practice <boss> [health%] [phase <1-4>]` | Spawn a named boss at an exact health percent or phase preset. |
| `/practice phase <1-4>` | Jump the active practice boss to a phase preset. |
| `/practice clear` | Despawn the active practice boss. |

## Compatibility and limits

- Works with tModLoader for Terraria 1.4.4. Modded bosses appear automatically when their mod is enabled and their NPC sets `NPC.boss = true` or `NPCID.Sets.ShouldBeCountedAsBoss`.
- Practice bosses are tracked server-side; modded `OnKill` hooks are skipped so practice does not count toward a mod's own boss progression. The menu sends requests to the server in multiplayer and syncs the active boss, but multiplayer was not tested with a second client.
- Screenshots come from a headless tModLoader run with an isolated save and a scratch test mod containing two bosses (`Clockwork Warden` and `Gear Golem`). The test mod is not shipped with Boss Practice Modded.

## Development

```bash
dotnet run --project tests   # pure catalog, phase, lookup and command tests, no tModLoader needed
scripts/gate.sh              # format check, tests, then the full mod build and package when tModLoader is installed
```

The mod build needs a local tModLoader install (`TML_DIR` overrides the Steam path). CI runs the format check and pure tests, since tModLoader is not available on GitHub runners.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
