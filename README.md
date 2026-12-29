# Boss Practice Modded

Practise any Terraria boss from the point you keep dying at. Press P, pick a boss, choose a health preset, and fight it as many times as you like. Phase presets set starting health. The boss controls its phase changes. Your attempts and best times are saved.

[![CI](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/boss-practice-modded/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/boss-practice-modded)](https://github.com/cjber/boss-practice-modded/releases)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858150482) · [Releases](https://github.com/cjber/boss-practice-modded/releases)

## Install

Requires tModLoader for Terraria 1.4.4. Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858150482) or find Boss Practice Modded in tModLoader under Workshop > Manage Mods, then enable it. For multiplayer, enable it on the server and on every client.

To build from source you need the .NET 8 SDK. Run `scripts/gate.sh` and copy `dist/boss-practice-modded.tmod` into your tModLoader `Mods` folder. Set `TML_DIR` if tModLoader is not in the default Steam folder.

## Quickstart

1. Enter a world and press P (rebindable in Settings > Controls).
2. Pick a boss from the list. Type in the search box, or use the arrows above the list to filter by mod.
3. Choose a health preset and click Spawn boss.
4. Fight. The active boss panel shows health, the attempt timer and the phase preset buttons that set the boss's health.

## Fight in your own arena

The Practice Beacon builds three rows of platforms. Two campfires on the lowest row and two heart lanterns under the middle row help you recover health while you dodge.

![Eye of Cthulhu above the arena with 1,399 of 2,800 health](docs/screenshots/arena-fight.png)

The Phase 2 preset starts the Eye just below half health. The boss controls when it transforms.

## Place a Practice Beacon

Craft the beacon at a work bench from 50 stone blocks, 30 wood and 5 torches. Right-click it to respawn beside it and to build the arena in the air above: three platform rows, two campfires and two heart lanterns. Pieces only go on empty tiles, so your builds stay, and mining the beacon takes the arena down. Right-click again to repair a damaged arena.

![Practice Beacon beside the player under the lowest platform](docs/screenshots/beacon.png)

You return to the beacon when you respawn.

## Pick any boss

Press P to open the list of every loaded boss, vanilla or modded. A boss made of several parts is one entry: the Twins spawn as both eyes and the Moon Lord is one fight. Choose Phase 1 (full health), Phase 2 (just under 50%), Phase 3 (just under 25%) or Final (just under 10%). The boss controls its phase changes.

![Eye of Cthulhu selected with one attempt and no clears](docs/screenshots/menu.png)

Choose a boss on the left and its starting health on the right.

## Time every attempt

Each attempt is timed. Your character keeps attempts and the last result for each boss, with separate best clear times for each starting preset. Use the active boss panel to set health mid-fight. The boss controls its phase changes. Practice drops no loot and sets no boss-defeat flags, so it never moves your world forward.

![Active fight with a running timer and a saved Phase 2 best time](docs/screenshots/active-boss.png)

Compare the current attempt with your best time for the same preset.

## Find a boss fast

Type in the search box or use the mod filter to narrow the list as you go. Skeletron is one entry, whichever of its parts you fight. Use chat to choose a custom health percentage or one of the same presets. `/practice list [mod]`, `/practice <boss> [health%] [phase <1-4>]`, `/practice phase <1-4>`, `/practice clear`, `/practice records [boss]` and `/practice resetrecords [boss]`.

![Skeletron selected above Skeletron Prime in the search results](docs/screenshots/search.png)

Searching for `skel` finds both bosses. Skeletron appears once, even though it has several parts.

## Start at any health

![King Slime with 740 of 2,000 health and the spawn message in chat](docs/screenshots/custom-health.png)

Use the boss name shown by `/practice list`. In English, `/practice king slime 37%` starts King Slime at 37% health.

## Settings

Turn on auto respawn to restart the same boss with the same starting health or preset after you die, with a delay you choose. Arena cleanup removes other hostile enemies when a practice fight starts or ends. Town NPCs, critters and target dummies stay.

![Server settings for boss respawns, delay and arena cleanup](docs/screenshots/config.png)

Set the delay in seconds or turn automatic respawns off.

![Chat line after each attempt enabled in Your Practice Settings](docs/screenshots/client-config.png)

Turn off the chat line in Your Practice Settings to keep recording attempts quietly.

## Records

Records follow your character between worlds. A run from a custom health percent counts as an attempt but has no best time. In multiplayer, the server works out the result and sends it to the player the boss was spawned for. That player's game saves the record and prints the chat lines, and the `/practice records` commands read only your own character. Turn the chat lines off in the client config. Setting the active boss to another phase preset changes its health and starts a new attempt from that preset. Removing the mod leaves your character loadable.

## Languages

The mod is available in English, French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC counts as a boss. Modded bosses have no shared phase API, so phase presets set health thresholds and the boss controls its phase changes. For multiplayer, enable the mod on the server and on every client. Practice settings apply to everyone in the world, and the server builds a beacon's arena only when the player is within 12 tiles of it. Multiplayer is covered by headless server checks but was not tested with a second client.

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/boss-practice-modded/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)

## Development

```bash
dotnet run --project tests   # catalog, phase, record and command rules, no tModLoader needed
scripts/gate.sh              # format check, tests, mod build and package into dist/
scripts/smoke.sh             # headless server load and in-game checks, after the gate
scripts/capture.sh .         # rebuilds docs/screenshots from real vanilla captures
python3 scripts/draw_beacon.py # redraws the beacon art and the icon
```

The mod build needs a local tModLoader install. `scripts/capture.sh` needs the Steam tModLoader client and a virtual display (Xvfb), runs muted on its own display and builds a test-only helper from `capture/` that is never packaged. CI installs the pinned tModLoader from `scripts/tml-version.txt`, runs the gate and the smoke, and uploads the `.tmod`.

A release is a signed `vX.Y.Z` tag on `main` matching `BossPracticeModded/build.txt`. `release.yml` attaches the `.tmod` and the CHANGELOG notes to the GitHub release.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
