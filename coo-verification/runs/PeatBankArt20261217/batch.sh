#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/PeatBankArt20261217"
work=$(cat "$r/new-player-dir")
app=GroundRecipeEvidence
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/$app.app/Contents/MacOS/Peat Bank Art" -batchmode -logFile "$d/Player.log" -screen-fullscreen 0 -screen-width 1600 -screen-height 1000 > "$d/stdout.log" 2>&1
