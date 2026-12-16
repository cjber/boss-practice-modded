# AGENTS.md

tModLoader (Terraria) mod that opens a searchable in-game menu for spawning any loaded boss,
vanilla or modded, at a chosen starting phase or health. Mod sources live in `BossPracticeModded/`;
the Terraria-free catalog, phase, health and command logic in
`BossPracticeModded/Common/BossCatalog.cs` has no tModLoader types so `tests/` runs without it.

## Commands

- Setup: .NET 8 SDK; tModLoader installed through Steam for the mod build (`TML_DIR` overrides its path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build and package to `dist/boss-practice-modded.tmod`).
- Tests only: `dotnet run --project tests`.
- Release: none yet; the packaged mod is `dist/boss-practice-modded.tmod`.

## Conventions

- Keep Terraria-free logic in `BossPracticeModded/Common/BossCatalog.cs` and test it in `tests/Program.cs`.
- User-facing text lives in `BossPracticeModded/Localization/*.hjson`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.
- Practice spawns are tracked server-side so they leave no loot and set no boss flags.

## Standards

- `repo-standards`

## Waivers

- RS-14: no tagged releases yet; the mod ships through the tModLoader Mod Browser.
