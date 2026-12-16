#!/usr/bin/env bash
# Runs the pure-logic tests, then builds and packages the mod when tModLoader is installed.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
dotnet format whitespace . --folder --verify-no-changes
dotnet run --project tests
tml=${TML_DIR:-$HOME/.local/share/Steam/steamapps/common/tModLoader}
if [[ ! -f $tml/tMLMod.targets ]]; then
  echo "tModLoader not found at $tml: skipped the mod build"
  exit 0
fi
# Package into a repo-local save directory so the build never writes to your own tModLoader data.
save=$PWD/.tml-save
dotnet build BossPracticeModded/BossPracticeModded.csproj -p:TmlDir="$tml" "-p:ExtraBuildModFlags=-tmlsavedirectory $save"
mkdir -p dist
cp "$save/Mods/BossPracticeModded.tmod" dist/boss-practice-modded.tmod
echo "packaged dist/boss-practice-modded.tmod"
