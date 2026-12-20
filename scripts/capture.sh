#!/usr/bin/env bash
# Rebuilds docs/screenshots from a fresh fixed-seed world with the mod and the test-only capture helper loaded.
# Runs the tModLoader client on its own Xvfb display with a repo-local profile; never the user's display or saves.
set -euo pipefail
# Steam needs a D-Bus session bus. When the caller has none and dbus-daemon is
# available, start and own a private no-fork session daemon, export its address,
# and stop and reap it from cleanup. The daemon PID is $!, never parsed text.
private_bus_pid=
private_bus_address=
bus_address_file=
cleanup_private_bus() {
  if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    kill -TERM "$private_bus_pid" 2>/dev/null || true
    wait "$private_bus_pid" 2>/dev/null || true
  fi
  private_bus_pid=
  if [[ -n ${bus_address_file:-} ]]; then
    rm -f "$bus_address_file"
    bus_address_file=
  fi
}
if [[ -z ${DBUS_SESSION_BUS_ADDRESS:-} ]] && command -v dbus-daemon >/dev/null 2>&1; then
  private_bus_pending=
  request_private_bus_stop() {
    private_bus_pending=$1
    if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
      kill -TERM "$private_bus_pid" 2>/dev/null || true
    fi
  }
  trap cleanup_private_bus EXIT
  trap 'request_private_bus_stop 130' INT
  trap 'request_private_bus_stop 143' TERM
  bus_address_file=$(mktemp "${TMPDIR:-/tmp}/capture-dbus-address.XXXXXX")
  dbus-daemon --session --nofork --print-address=1 > "$bus_address_file" 2>/dev/null &
  private_bus_pid=$!
  set +e
  for _ in {1..200}; do
    [[ -s $bus_address_file ]] && break
    [[ -n ${private_bus_pending:-} ]] && break
    kill -0 "$private_bus_pid" 2>/dev/null || break
    sleep 0.05
  done
  if [[ -s $bus_address_file ]]; then
    if ! IFS= read -r private_bus_address < "$bus_address_file"; then
      private_bus_address=
    fi
  fi
  set -e
  rm -f "$bus_address_file"
  bus_address_file=
  if [[ -n ${private_bus_pending:-} ]]; then
    cleanup_private_bus
    exit "$private_bus_pending"
  fi
  if [[ -z ${private_bus_address:-} || ! ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    cleanup_private_bus
    echo "could not start private D-Bus session" >&2
    exit 1
  fi
  export DBUS_SESSION_BUS_ADDRESS="$private_bus_address"
  trap 'cleanup_private_bus; exit 130' INT
  trap 'cleanup_private_bus; exit 143' TERM
fi
cd "$(dirname "$0")/.."

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export SDL_AUDIODRIVER=${CAPTURE_SDL_AUDIO:-disk} SDL_DISKAUDIOFILE=/dev/null
export ALSOFT_DRIVERS=null
tml=${TML_DIR:-$HOME/.local/share/Steam/steamapps/common/tModLoader}
if [[ ! -f $tml/tModLoader.dll || ! -f $tml/tMLMod.targets ]]; then
  echo "tModLoader not found at $tml (set TML_DIR to your tModLoader install)" >&2
  exit 1
fi
if [[ ! -f dist/boss-practice-modded.tmod ]]; then
  echo "dist/boss-practice-modded.tmod not found: run scripts/gate.sh first" >&2
  exit 1
fi

wait_for_other_captures() {
  local deadline=$((SECONDS + ${CAPTURE_WAIT:-420}))
  local busy
  while (( SECONDS < deadline )); do
    busy=
    for proc in /proc/[0-9]*; do
      [[ -r $proc/cmdline ]] || continue
      local pid=${proc#/proc/}
      [[ $pid == "$$" ]] && continue
      local cmd
      cmd=$(tr '\0' ' ' < "$proc/cmdline" 2>/dev/null || true)
      if [[ $cmd =~ ^(/usr/bin/)?bash\ (\./)?scripts/capture\.sh ]]; then
        local cwd
        cwd=$(readlink "$proc/cwd" 2>/dev/null || true)
        if [[ -n $cwd && $cwd != "$PWD" ]]; then
          busy="another capture script ($pid)"
          break
        fi
      fi
      if [[ $cmd == *tModLoader.dll* && $cmd != *" -server "* && $cmd != *" -build "* ]]; then
        busy="another tModLoader client ($pid)"
        break
      fi
    done
    if [[ -z $busy ]]; then
      return 0
    fi
    echo "waiting for $busy"
    sleep 3
  done
  echo "timed out waiting for other capture runs" >&2
  exit 1
}

wait_for_other_captures

shots=(arena-fight beacon menu active-boss search config)
save=$PWD/.cache/capture
out=$save/out
build_dir=$PWD/.build/BossPracticeModdedCapture
world=BossPracticeModdedCapture
rm -rf "$save" "$build_dir"
mkdir -p "$save/Mods" "$save/Worlds" "$save/home/.steam" "$out"

# Isolate tModLoader's logs and runtime directory under the repo-local capture save.
run_tml=$save/tml
mkdir -p "$run_tml/tModLoader-Logs"
for entry in "$tml"/*; do
  if [[ $(basename "$entry") == tModLoader-Logs ]]; then
    continue
  fi
  ln -s "$entry" "$run_tml/$(basename "$entry")"
done
rm "$run_tml/tModLoader.dll"
cp "$tml/tModLoader.dll" "$run_tml/tModLoader.dll"

# Build the test-only capture helper mod into the capture save; it is never part of dist/.
# No shared compiler or node reuse: a build server left behind would inherit the capture lock.
export DOTNET_CLI_USE_MSBUILD_SERVER=0
dotnet build capture/BossPracticeModdedCapture/BossPracticeModdedCapture.csproj -c Debug \
  -p:UseSharedCompilation=false -nodeReuse:false -p:TmlDir="$tml" "-p:ExtraBuildModFlags=-tmlsavedirectory $save" > "$save/helper-build.log" 2>&1 || {
  tail -n 60 "$save/helper-build.log" >&2
  exit 1
}
if [[ ! -f $save/Mods/BossPracticeModdedCapture.tmod ]]; then
  echo "capture helper did not build into $save/Mods" >&2
  exit 1
fi

cp dist/boss-practice-modded.tmod "$save/Mods/BossPracticeModded.tmod"
printf '[\n  "BossPracticeModded",\n  "BossPracticeModdedCapture"\n]\n' > "$save/Mods/enabled.json"
cat > "$save/config.json" <<'EOF'
{
  "Language": "en-US",
  "Fullscreen": false,
  "WindowMaximized": false,
  "WindowBorderless": true,
  "DisplayWidth": 1600,
  "DisplayHeight": 900,
  "UIScale": 1.0,
  "Zoom": 2.0,
  "MapEnabled": false,
  "AutoSave": false,
  "ShowItemText": true,
  "SeenFirstLaunchModderWelcomeMessage": true,
  "ShowFirstLaunchWelcomeMessage": false,
  "BetaUpgradeWelcomed144": true
}
EOF
ln -sfn "$HOME/.local/share/Steam/linux64" "$save/home/.steam/sdk64"

export LD_LIBRARY_PATH="$tml/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"

# tModLoader's client needs a running Steam client. Start a temporary headless one on its own Xvfb
# when none is running, and stop only the processes started here.
steam_display=
steam_xvfb_pid=
steam_start_pid=
started_steam=0
if ! ps -eo comm= | grep -qx steamwebhelper; then
  started_steam=1
  for n in $(seq 150 199); do
    if [[ ! -e /tmp/.X11-unix/X$n && ! -e /tmp/.X$n-lock ]]; then
      steam_display=$n
      break
    fi
  done
  if [[ -z $steam_display ]]; then
    echo "no free X display for Steam" >&2
    exit 1
  fi
  Xvfb ":$steam_display" -screen 0 1024x768x24 -nolisten tcp > "$save/steam-xvfb.log" 2>&1 &
  steam_xvfb_pid=$!
  sleep 1
  setsid env DISPLAY=":$steam_display" steam -silent -nobrowser -noreactlogin -nobootstrapupdate -skipinitialbootstrap \
    > "$save/steam.log" 2>&1 &
  steam_start_pid=$!
  deadline=$((SECONDS + 60))
  while (( SECONDS < deadline )); do
    if ps -eo comm= | grep -qx steamwebhelper; then
      sleep 25
      break
    fi
    sleep 1
  done
  if ! ps -eo comm= | grep -qx steamwebhelper; then
    echo "temporary Steam did not start" >&2
    tail -n 40 "$save/steam.log" >&2 || true
    exit 1
  fi
fi

client_pid=
gen_pid=
cleanup() {
  set +e
  trap - EXIT INT TERM
  if [[ -n ${gen_pid:-} ]] && kill -0 "$gen_pid" 2>/dev/null; then
    kill "$gen_pid" 2>/dev/null
    wait "$gen_pid" 2>/dev/null
  fi
  if [[ -n ${client_pid:-} ]]; then
    for _ in 1 2 3; do
      kill -0 "$client_pid" 2>/dev/null || break
      sleep 1
    done
    kill -- -"$client_pid" 2>/dev/null
    kill "$client_pid" 2>/dev/null
    sleep 1
    kill -9 -- -"$client_pid" 2>/dev/null
    wait "$client_pid" 2>/dev/null
  fi
  if (( started_steam )); then
    DISPLAY=":$steam_display" steam -shutdown >/dev/null 2>&1 || true
    sleep 4
    # Steam starts its own sessions, so stop everything that runs on this Steam's private display.
    for signal in TERM KILL; do
      for env in /proc/[0-9]*/environ; do
        if { tr "\0" "\n" < "$env"; } 2>/dev/null | grep -qx "DISPLAY=:$steam_display"; then
          pid=${env#/proc/}
          kill -"$signal" "${pid%/environ}" 2>/dev/null || true
        fi
      done
      sleep 2
    done
    if [[ -n ${steam_xvfb_pid:-} ]] && kill -0 "$steam_xvfb_pid" 2>/dev/null; then
      kill "$steam_xvfb_pid" 2>/dev/null || true
      wait "$steam_xvfb_pid" 2>/dev/null || true
    fi
  fi
  cleanup_private_bus
}
trap cleanup EXIT INT TERM

# Generate a fresh small world on a dedicated server so the client opens the same fixed scene.
genlog=$save/gen.log
fifo=$save/gen.stdin
mkfifo "$fifo"
exec 3<>"$fifo"
port=$((20000 + (RANDOM % 20000)))
( cd "$run_tml" && exec env -u BOSS_PRACTICE_CAPTURE dotnet "$run_tml/tModLoader.dll" \
    -server -nosteam -tmlsavedirectory "$save" -modpath "$save/Mods" \
    -world "$save/Worlds/$world.wld" -autocreate 1 -seed boss-practice-capture -worldname "$world" -port "$port" ) \
  <&3 > "$genlog" 2>&1 &
gen_pid=$!
deadline=$((SECONDS + 180))
ready=0
while (( SECONDS < deadline )); do
  if ! kill -0 "$gen_pid" 2>/dev/null; then
    echo "world generation server exited early" >&2
    tail -n 60 "$genlog" >&2 || true
    exit 1
  fi
  if grep -q 'Server started' "$genlog" 2>/dev/null; then
    ready=1
    break
  fi
  sleep 1
done
if (( ! ready )); then
  echo "timed out generating the capture world" >&2
  tail -n 80 "$genlog" >&2 || true
  exit 1
fi
printf 'exit\n' >&3
wait "$gen_pid" || true
gen_pid=
exec 3>&-
rm -f "$fifo"
printf '[\n  "BossPracticeModded",\n  "BossPracticeModdedCapture"\n]\n' > "$save/Mods/enabled.json"

export CAPTURE_SAVE="$save" CAPTURE_TML="$run_tml"
export CAPTURE_WORLD="$world" CAPTURE_OUT="$out" CAPTURE_SHOTS=
clientlog=$run_tml/tModLoader-Logs/client.log

run_client() {
  local logfile=$1
  local player_only=$2
  rm -f "$clientlog"
  export CAPTURE_PLAYER_ONLY="$player_only"
  setsid xvfb-run -n "$((400 + RANDOM % 400))" -a -s "-screen 0 1600x900x24 -nolisten tcp" bash -c '
    export HOME="$CAPTURE_SAVE/home"
    export XDG_DATA_HOME="$CAPTURE_SAVE/home/.local/share"
    export XDG_CONFIG_HOME="$CAPTURE_SAVE/home/.config"
    export XDG_CACHE_HOME="$CAPTURE_SAVE/home/.cache"
    export LD_LIBRARY_PATH="$CAPTURE_TML/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
    export SDL_AUDIODRIVER=${CAPTURE_SDL_AUDIO:-disk} ALSOFT_DRIVERS=null SDL_VIDEODRIVER=x11 GDK_BACKEND=x11 XDG_SESSION_TYPE=x11
    export BOSS_PRACTICE_CAPTURE=1
    export BOSS_PRACTICE_CAPTURE_PLAYER_ONLY="$CAPTURE_PLAYER_ONLY"
    export BOSS_PRACTICE_CAPTURE_DIR="$CAPTURE_OUT"
    export BOSS_PRACTICE_CAPTURE_SHOTS="$CAPTURE_SHOTS"
    unset WAYLAND_DISPLAY
    cd "$CAPTURE_TML"
    if [[ $CAPTURE_PLAYER_ONLY == 1 ]]; then
      exec dotnet "$CAPTURE_TML/tModLoader.dll" -nosteam -nosound \
        -tmlsavedirectory "$CAPTURE_SAVE" -modpath "$CAPTURE_SAVE/Mods"
    else
      exec dotnet "$CAPTURE_TML/tModLoader.dll" -nosteam -nosound \
        -tmlsavedirectory "$CAPTURE_SAVE" -modpath "$CAPTURE_SAVE/Mods" \
        -skipselect "Capture:$CAPTURE_WORLD"
    fi
  ' > "$logfile" 2>&1 &
  client_pid=$!

  local deadline=$((SECONDS + ${CAPTURE_CLIENT_TIMEOUT:-300}))
  local captured=0
  while (( SECONDS < deadline )); do
    if grep -q 'BOSS_PRACTICE_CAPTURE DONE' "$clientlog" 2>/dev/null; then
      captured=1
      break
    fi
    if grep -q 'BOSS_PRACTICE_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
      break
    fi
    if grep -q 'Please ensure Steam is logged in\|/FATAL]' "$clientlog" 2>/dev/null; then
      break
    fi
    if ! kill -0 "$client_pid" 2>/dev/null; then
      break
    fi
    sleep 1
  done
  if grep -q 'BOSS_PRACTICE_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
    echo "capture mode reported a failure" >&2
    grep 'BOSS_PRACTICE_CAPTURE' "$clientlog" >&2 || true
    exit 1
  fi
  if (( ! captured )); then
    echo "timed out waiting for the capture run" >&2
    tail -n 100 "$clientlog" >&2 || true
    tail -n 40 "$logfile" >&2 || true
    if [[ $player_only == 1 ]]; then
      kill -- -"$client_pid" 2>/dev/null || true
      sleep 1
      kill -9 -- -"$client_pid" 2>/dev/null || true
      wait "$client_pid" 2>/dev/null || true
      client_pid=
      return 1
    fi
    exit 1
  fi
  for _ in 1 2 3 4 5; do
    if ! kill -0 "$client_pid" 2>/dev/null; then break; fi
    sleep 1
  done
  kill -- -"$client_pid" 2>/dev/null || true
  sleep 1
  kill -9 -- -"$client_pid" 2>/dev/null || true
  wait "$client_pid" 2>/dev/null || true
  client_pid=
}

# First client pass creates the Capture player at PostSetupContent, then exits from the main menu.
# tModLoader stalls on its very first launch into an empty save directory and starts normally on the
# next one, so the first pass is retried with a short deadline.
for attempt in 1 2 3; do
  CAPTURE_CLIENT_TIMEOUT=120 run_client "$save/player.stdout.log" 1 && break
  [[ $attempt == 3 ]] && { echo "capture player pass failed after 3 starts" >&2; exit 1; }
done
# A frame can be rejected (dark, blank, a black band); only those shots are taken again.
failed=
for round in 1 2 3; do
  export CAPTURE_SHOTS=$failed
  run_client "$save/client.stdout.log" 0
  failed=$(python3 scripts/validate_shots.py "$out" "$failed" | paste -sd, -)
  [[ -z $failed ]] && break
  [[ $round == 3 ]] && { echo "rejected after 3 runs: $failed" >&2; exit 1; }
  echo "taking again: $failed"
done

mkdir -p docs/screenshots
for shot in "${shots[@]}"; do
  cp "$out/$shot.png" "docs/screenshots/$shot.png"
done
echo "captured docs/screenshots/: ${shots[*]}"
