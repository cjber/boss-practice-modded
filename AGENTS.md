# AGENTS.md

Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3858150482 (item ID `3858150482`, also the GitHub repo homepage).

tModLoader (Terraria) mod that opens a searchable in-game menu for spawning any loaded boss, vanilla or modded, at a chosen starting phase or health. Mod sources live in `BossPracticeModded/`; the Terraria-free catalog, phase, health and command logic in `BossPracticeModded/Common/BossCatalog.cs` has no tModLoader types so `tests/` runs without it.

## Commands

- Setup: .NET 8 SDK and tModLoader 1.4.4 (`TML_DIR` overrides the Steam path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build into `.tml-save/`, package to `dist/boss-practice-modded.tmod`). Fails when tModLoader is missing.
- Tests only: `dotnet run --project tests`.
- Load smoke: `scripts/smoke.sh` after the gate (headless server on a small world, running the `BOSS_PRACTICE_TEST=1` checks in `BossPracticeTestSystem`).
- Capture: `mod_visual_proof.py --repo . capture` (holds the machine-wide `MOD_CAPTURE_LOCK`) runs `scripts/capture.sh .`, which rebuilds `docs/screenshots/` from a vanilla world with the `capture/BossPracticeModdedCapture` client helper (Steam tModLoader, Xvfb, muted). The helper is test-only and never packaged.
- Icon: `python3 scripts/draw_beacon.py` redraws the beacon item and tile art and the icon (80, 30 and 400 px).
- Release: push a signed `vX.Y.Z` tag on `main` matching `BossPracticeModded/build.txt`; `release.yml` builds with the pinned tModLoader and attaches the `.tmod` and CHANGELOG notes to the GitHub release. Workshop updates go to the existing item 3858150482 (never publish a new item): the user publishes from tModLoader's Mod Sources menu on their desktop through their running Steam, pasting the CHANGELOG notes.

## Conventions

- Keep Terraria-free logic in `BossPracticeModded/Common/BossCatalog.cs` and test it in `tests/Program.cs`.
- User-facing text lives in `BossPracticeModded/Localization/*.hjson`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.
- Attempt and record rules are Terraria-free in `BossPracticeModded/Common/PracticeRecords.cs`; records save per player through `BossPracticePlayer` SaveData/LoadData.
- Practice spawns are tracked server-side so they leave no loot and set no boss flags; `PracticeGlobalNpc.PreKill` returns false for them.

## Standards

- `repo-standards`
- `game-mod`
- `terraria-mod`

## Waivers

None.
