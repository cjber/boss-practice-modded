# Boss Practice Modded

Spawn and phase-jump any boss, vanilla or modded, from a searchable in-game menu.

![Boss Practice menu filtered to two bosses from a test mod, with Clockwork Warden spawned at 49% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/menu.png)

## Features

- **Every loaded boss:** vanilla bosses and bosses added by other mods appear automatically, with their source mod shown.
- **Search and mod filter:** type to match bosses or mod names, and cycle All bosses, Vanilla and each loaded mod.
- **Phase selection:** choose Phase 1 (100%), Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%) before spawning.
- **Phase jumps:** move the active practice boss to any phase threshold while you fight, with live health shown in the menu.
- **Despawn and replace:** one active practice boss at a time; spawning another replaces it, and Despawn removes it.
- **No rewards or flags:** practice bosses drop no loot, run no modded OnKill hooks and set no world progression flags.
- **Chat commands:** `/practice list [mod]`, `/practice <boss> [health%] [phase <1-4>]`, `/practice phase <1-4>`, `/practice clear`.

![Active practice boss jumped to 9% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/phase-jump.png)

![Modded boss spawned in the world at 49% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/world-boss.png)

## How to use

1. Enable Boss Practice Modded and enter a world.
2. Press **P** (rebindable in Settings > Controls) to open the Boss Practice menu.
3. Pick a boss from the list, using the search box or the arrow buttons above the list to filter by mod.
4. Choose a starting phase and click **Spawn boss**. The active boss panel shows live health, phase-jump buttons and **Despawn**.
5. Click a jump button to move the active boss under 50%, under 25% or under 10% health, or back to full health.

Modded bosses have no shared phase API, so the phase presets use health thresholds: the boss starts just under the chosen threshold so health-gated phase logic triggers on its first AI tick. Use `/practice <boss> <percent>` for an exact starting health.

![Searching for gear after filtering to a test mod](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/search.png)

## Compatibility

Works with tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC sets `NPC.boss = true` or `NPCID.Sets.ShouldBeCountedAsBoss`. Multiplayer uses request packets to the server and active boss state sync; singleplayer and the menu were verified headlessly with a test mod, while a second multiplayer client was not tested.

Source, issues and changelog: https://github.com/cjber/boss-practice-modded
