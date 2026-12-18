# Boss Practice Modded

Practise any Terraria boss from the phase you keep dying at. Press P, pick a boss, choose a starting phase or health, and fight it as many times as you like. Your attempts and best times are saved.

## Gallery

- docs/screenshots/menu.png: The menu lists every loaded boss. Eye of Cthulhu is selected, with its phase presets and best times on the right.
- docs/screenshots/boss-in-world.png: Start any boss straight into its second phase: Eye of Cthulhu spawned at the Phase 2 preset, already in its toothy form, with the spawn message in chat.
- docs/screenshots/active-boss.png: The active boss panel shows the running attempt timer. The best time comes from an earlier clear.
- docs/screenshots/search.png: Searching narrows the list as you type. Skeletron is one entry, whichever of its parts you fight.
- docs/screenshots/config.png: Settings for auto respawn, the respawn delay and clearing other enemies.

## What you get

- Every loaded boss, vanilla or modded, in a searchable list with a mod filter. A boss made of several parts is one entry: The Twins spawn as both eyes and the Moon Lord is one fight.
- Start at Phase 1, Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%), and jump the boss to another phase while you fight. Bosses with no phases, such as the Eater of Worlds, offer full health only.
- An attempt timer, with your attempts, last result and best clear time for every boss and starting phase. Chat lines report each clear and each death, and you can turn them off.
- Optional auto respawn after you die, and optional arena cleanup that removes other hostile enemies.
- Practice drops no loot and sets no boss-defeat flags, so it never moves your world forward.
- The Wall of Flesh needs the Underworld and tells you so anywhere else.

## How to use it

1. Enter a world and press P (rebindable in Settings > Controls).
2. Pick a boss, using the search box or the mod filter.
3. Choose a starting phase and click Spawn boss.
4. Click a jump button in the active boss panel to move to another phase.

Chat commands: `/practice list [mod]`, `/practice <boss> [health%] [phase <1-4>]`, `/practice phase <1-4>`, `/practice clear`, `/practice records [boss]` and `/practice resetrecords [boss]`.

## Records and multiplayer

Records are saved in your character, per boss and starting phase. In multiplayer the server works out each result and sends it to the player the boss was spawned for, whose game saves it and prints the chat lines. Practice settings apply to everyone in the world. Enable the mod on the server and on every client. Multiplayer was not tested with a second client.

## Compatibility

tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC counts as a boss. Modded bosses have no shared phase API, so presets use health thresholds.

Source, issues and changelog: https://github.com/cjber/boss-practice-modded
