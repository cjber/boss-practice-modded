[![Source on GitHub](https://img.shields.io/badge/source-GitHub-181717?logo=github)](https://github.com/cjber/boss-practice-modded) [![Discord](https://img.shields.io/badge/help-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/FpHugGxRJY)

Practise any Terraria boss from the point you keep dying at. Press P, pick a boss, choose a health preset, and fight it as many times as you like. Place a Practice Beacon to build an arena and respawn beside it.

## Fight in your own arena

The Practice Beacon builds three rows of platforms. Two campfires on the lowest row and two heart lanterns under the middle row help you recover health while you dodge.

![Eye of Cthulhu above the arena with 1,399 of 2,800 health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/arena-fight.png)

The Phase 2 preset starts the Eye just below half health. The boss controls when it transforms.

## Place a Practice Beacon

Craft the beacon at a work bench from 50 stone blocks, 30 wood and 5 torches. Right-click it to respawn beside it and to build the arena in the air above: three platform rows, two campfires and two heart lanterns. Pieces only go on empty tiles, so your builds stay, and mining the beacon takes the arena down. Right-click again to repair a damaged arena.

![Practice Beacon beside the player under the lowest platform](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/beacon.png)

You return to the beacon when you respawn.

## Pick any boss

Press P to open the list of every loaded boss, vanilla or modded. A boss made of several parts is one entry: the Twins spawn as both eyes and the Moon Lord is one fight. Choose Phase 1 (full health), Phase 2 (just under 50%), Phase 3 (just under 25%) or Final (just under 10%). The boss controls its phase changes.

![Eye of Cthulhu selected with one attempt and no clears](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/menu.png)

Choose a boss on the left and its starting health on the right.

## Time every attempt

Each attempt is timed. Your character keeps attempts and the last result for each boss, with separate best clear times for each starting preset. Use the active boss panel to set health mid-fight. The boss controls its phase changes. Practice drops no loot and sets no boss-defeat flags, so it never moves your world forward.

![Active fight with a running timer and a saved Phase 2 best time](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/active-boss.png)

Compare the current attempt with your best time for the same preset.

## Find a boss fast

Type in the search box or use the mod filter to narrow the list as you go. Skeletron is one entry, whichever of its parts you fight. Use chat to choose a custom health percentage or one of the same presets. `/practice list [mod]`, `/practice <boss> [health%] [phase <1-4>]`, `/practice phase <1-4>`, `/practice clear`, `/practice records [boss]` and `/practice resetrecords [boss]`.

![Skeletron selected above Skeletron Prime in the search results](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/search.png)

Searching for `skel` finds both bosses. Skeletron appears once, even though it has several parts.

## Start at any health

![King Slime with 740 of 2,000 health and the spawn message in chat](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/custom-health.png)

Use the boss name shown by `/practice list`. In English, `/practice king slime 37%` starts King Slime at 37% health.

## Settings

Turn on auto respawn to restart the same boss with the same starting health or preset after you die, with a delay you choose. Arena cleanup removes other hostile enemies when a practice fight starts or ends. Town NPCs, critters and target dummies stay.

![Server settings for boss respawns, delay and arena cleanup](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/config.png)

Set the delay in seconds or turn automatic respawns off.

![Chat line after each attempt enabled in Your Practice Settings](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/client-config.png)

Turn off the chat line in Your Practice Settings to keep recording attempts quietly.

## Languages

The mod is available in English, French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC counts as a boss. Modded bosses have no shared phase API, so phase presets set health thresholds and the boss controls its phase changes. For multiplayer, enable the mod on the server and on every client. Practice settings apply to everyone in the world, and the server builds a beacon's arena only when the player is within 12 tiles of it. Multiplayer is covered by headless server checks but was not tested with a second client.

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/boss-practice-modded/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
