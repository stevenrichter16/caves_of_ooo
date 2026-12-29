#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/WorkshopOrePickup20261213"
work=$(cat "$r/refined-player-dir")
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/RouteQuotes.app/Contents/MacOS/Workshop Loading Advice" -batchmode -logFile "$d/Player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 > "$d/stdout.log" 2>&1
