# Boss Practice Modded

Spawn any loaded boss, vanilla or modded, at the phase or health you choose. Press P to open a searchable menu, pick a boss and a starting phase, then jump it to another phase while you fight.

![Boss Practice menu filtered to two bosses from a test mod, with Clockwork Warden selected at Phase 2 and spawned at 49% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/menu.png)

The Boss Practice menu with the filter set to a test mod. Clockwork Warden is selected at Phase 2, and the active boss panel shows 49% health.

![Boss Practice menu after jumping Clockwork Warden to 9% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/phase-jump.png)

After clicking Final, the status line reports the jump and the active boss panel shows 9% health.

![Clockwork Warden spawned in the world above the player at 49% health](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/world-boss.png)

Clockwork Warden spawned above the player at 49% health, with the spawn message in chat.

## Features

- Every loaded boss: vanilla bosses and bosses added by other mods appear automatically, with their source mod shown in the menu.
- Search and mod filter: type to match boss names or mod names, and cycle All bosses, Vanilla, and each loaded mod.
- Phase selection: choose Phase 1 (100%), Phase 2 (under 50%), Phase 3 (under 25%) or Final (under 10%) before spawning.
- Phase jumps: move the active practice boss to any phase threshold while you fight, with live health shown in the menu.
- Auto respawn: optionally restart the same boss at the same phase after you or the boss die, with a delay you choose. The active boss panel shows the next attempt while you wait.
- Clear other enemies: optionally clear hostile enemies when spawning or despawning a practice boss. Town NPCs, critters and target dummies stay.
- Despawn and replace: one active practice boss at a time; spawning another replaces it, and Despawn removes it.
- Clean practice: practice bosses drop no loot, run no modded OnKill hooks and set no boss-defeat world flags.
- Chat commands: `/practice list [mod]`, `/practice <boss> [health%] [phase <1-4>]`, `/practice phase <1-4>` and `/practice clear`.

![Searching the boss list for gear after filtering to a test mod](https://raw.githubusercontent.com/cjber/boss-practice-modded/main/docs/screenshots/search.png)

Searching for "gear" after filtering to a test mod leaves Gear Golem, spawned at Phase 3 with 24% health.

## Usage

1. Enable Boss Practice Modded and enter a world.
2. Press P (rebindable in Settings > Controls) to open the Boss Practice menu.
3. Pick a boss from the list, using the search box or the arrow buttons above the list to filter by mod.
4. Choose a starting phase and click Spawn boss. The active boss panel shows live health, phase-jump buttons and Despawn.
5. Click a jump button to move the active boss under 50%, under 25% or under 10% health, or back to full health.

Modded bosses have no shared phase API, so the phase presets use health thresholds: the boss starts just under the chosen threshold so health-gated phase logic triggers on its first AI tick. Use `/practice <boss> <percent>` for an exact starting health.

## Compatibility

Works with tModLoader for Terraria 1.4.4. Modded bosses appear when their mod is enabled and their NPC sets `NPC.boss = true` or `NPCID.Sets.ShouldBeCountedAsBoss`. Auto respawn and arena cleanup are set in Settings > Mod Configs and apply to everyone in a multiplayer world. Multiplayer uses request packets to the server and syncs the active boss, pending respawn and its preset; singleplayer and the menu were verified headlessly with a test mod, while a second multiplayer client was not tested.

Source, issues and changelog: https://github.com/cjber/boss-practice-modded
