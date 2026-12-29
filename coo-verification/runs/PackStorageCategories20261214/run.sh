#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/PackStorageCategories20261214"
work=$(cat "$r/temp-player-dir")
app=ContainerCategories
case "$1" in prior-*) app=PadEvidence;; esac
d="$r/$1"
mkdir "$d"
COO_KEY_DRIVER="$d" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$work/$app.app/Contents/MacOS/Wellmeet Keeper Field" -batchmode -logFile "$d/Player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 > "$d/stdout.log" 2>&1
