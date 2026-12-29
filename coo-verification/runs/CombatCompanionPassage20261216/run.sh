#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/CombatCompanionPassage20261216"
work=$(cat "$r/new-player-dir")
app=GroundRecipeEvidence
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/$app.app/Contents/MacOS/Wellmeet Keeper Field" -batchmode -logFile "$d/Player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 > "$d/stdout.log" 2>&1
