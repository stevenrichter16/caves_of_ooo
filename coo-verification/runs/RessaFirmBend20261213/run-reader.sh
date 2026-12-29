#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/RessaFirmBend20261213"
work=$(cat "$r/temp-player-dir")
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/RouteQuotes.app/Contents/MacOS/Route Quote Check" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 > "$d/player.log" 2>&1
