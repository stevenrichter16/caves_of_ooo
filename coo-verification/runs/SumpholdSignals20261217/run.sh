#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/SumpholdSignals20261217"
work=$(cat "$r/new-player-dir")
app=GroundRecipeEvidence
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/$app.app/Contents/MacOS/Sumphold Signals" -logFile "$d/Player.log" -screen-fullscreen 0 -screen-width 1440 -screen-height 900 > "$d/stdout.log" 2>&1 &
player_pid=$!
for i in {1..120}; do
  if [[ -f "$d/ready" ]]; then
    "$PWD/Tools/PlayHarness/activate-player.sh" "$player_pid" || echo "Check player focus." >&2
    break
  fi
  kill -0 "$player_pid" 2>/dev/null || break
  sleep .25
done
wait "$player_pid"
