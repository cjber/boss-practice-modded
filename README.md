# Boss Practice Modded

Practise any Terraria boss from the phase you keep dying at. Press P, pick a boss, choose a starting phase or health, and fight it as many times as you like. Your attempts and best times are saved.

[![CI](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/boss-practice-modded)](https://github.com/cjber/boss-practice-modded/releases)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858150482) · [Releases](https://github.com/cjber/boss-practice-modded/releases)

![Boss Practice menu with Eye of Cthulhu selected and the Phase 2 preset chosen](docs/screenshots/menu.png)

The menu lists every loaded boss. Eye of Cthulhu is selected, with its phase presets and best times on the right.

## Install

Requires tModLoader for Terraria 1.4.4. Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858150482) or find Boss Practice Modded in tModLoader under Workshop > Manage Mods, then enable it. For multiplayer, enable it on the server and on every client.

To build from source you need the .NET 8 SDK. Run `scripts/gate.sh` and copy `dist/boss-practice-modded.tmod` into your tModLoader `Mods` folder. Set `TML_DIR` if tModLoader is not in the default Steam folder.

## Quickstart

1. Enter a world and press P (rebindable in Settings > Controls).
2. Pick a boss from the list. Type in the search box, or use the arrows above the list to filter by mod.
3. Choose a starting phase and click Spawn boss.
4. Fight. The active boss panel shows health, the attempt timer and the phase-jump buttons.

![Start any boss straight into its second phase: Eye of Cthulhu already in its toothy form at 49% health](docs/screenshots/boss-in-world.png)

Eye of Cthulhu spawned at the Phase 2 preset, already in its toothy form and at 49% health, with the spawn message in chat.

![Active boss panel showing the attempt timer and a saved best time](docs/screenshots/active-boss.png)

The active boss panel shows the running attempt timer. The best time comes from an earlier clear.

![Searching the boss list for "skel" shows Skeletron once, next to Skeletron Prime](docs/screenshots/search.png)

Searching narrows the list as you type. Skeletron is one entry, whichever of its parts you fight.

## Features

- Every loaded boss: Vanilla and modded bosses appear in the list, with their mod shown. A boss made of several parts is one entry: The Twins spawn as both eyes, Skeletron Prime as the head and arms, and the Moon Lord as one fight.
- Start where you want: Phase 1 (full health), Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%). The presets act on the whole encounter's health. Bosses with no phases, such as the Eater of Worlds, say so and offer full health only.
- Phase jumps: Move the boss to any phase while you fight it.
- Attempt tracker: Each attempt is timed. For every boss and starting phase the mod keeps your attempts, your last result (cleared, died or left) and your best clear time. The active boss panel and the boss details show them, and chat lines report each result.
- Auto respawn: Optionally restart the same boss at the same phase after you die, with a delay you choose.
- Arena cleanup: Optionally remove other hostile enemies when a practice fight starts or ends. Town NPCs, critters and target dummies stay.
- Clean practice: Every part of a practice boss drops no loot and sets no boss-defeat flags, so practising never moves your world forward. The Wall of Flesh needs the Underworld and tells you so anywhere else.

### Chat commands

| Command | Effect |
| --- | --- |
| `/practice list [mod]` | List loaded bosses, optionally for one mod. |
| `/practice <boss> [health%] [phase <1-4>]` | Spawn a boss at an exact health percent or a phase preset. |
| `/practice phase <1-4>` | Jump the active boss to a phase preset. |
| `/practice clear` | Despawn the active boss. |
| `/practice records [boss]` | Show your attempts and best times, for one boss or all. |
| `/practice resetrecords [boss]` | Clear your records, for one boss or all. |

![Boss Practice Modded config page](docs/screenshots/config.png)

Settings for auto respawn, the respawn delay and clearing other enemies.

## Records

Records are saved in your character, per boss and per starting phase, so they follow the character between worlds. A run from a custom health percent counts as an attempt but has no best time. In multiplayer, the server works out the result and sends it to the player the boss was spawned for. That player's game saves the record and prints the chat lines, and the `/practice records` commands read only your own character. Turn the chat lines off in the client config. Jumping the active boss to another phase starts a new attempt from that phase. Removing the mod leaves your character loadable.

## Compatibility

- tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC sets `NPC.boss` or `NPCID.Sets.ShouldBeCountedAsBoss`.
- Modded bosses have no shared phase API, so presets use health thresholds. The boss starts just under the chosen threshold so its phase logic triggers on the first tick. For an exact start, use the chat command.
- Practice settings apply to everyone in a multiplayer world. Multiplayer is covered by headless server checks, but was not tested with a second client.

## Development

```bash
dotnet run --project tests   # catalog, phase, record and command rules, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build and package into dist/
scripts/smoke.sh             # headless server load and in-game checks, after the gate
scripts/capture.sh .         # rebuilds docs/screenshots from real vanilla captures
python3 scripts/draw_icon.py # redraws the pixel icon
```

The mod build needs a local tModLoader install. `scripts/capture.sh` needs the Steam tModLoader client and a virtual display (Xvfb), runs muted on its own display and builds a test-only helper from `capture/` that is never packaged. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the smoke, and uploads the `.tmod`.

A release is a signed `vX.Y.Z` tag on `main` matching `BossPracticeModded/build.txt`. `release.yml` attaches the `.tmod` and the CHANGELOG notes to the GitHub release.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
