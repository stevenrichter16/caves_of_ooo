#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/WorkshopShift20261213"
p="$HOME/coo-builds/workshop-shift-20261213/WorkshopRoutes.app"
k="$r/$1"; test ! -e "$k/ready"; mkdir -p "$k"
ex=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$p/Contents/Info.plist")
export COO_KEY_DRIVER="$k" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib"
exec "$p/Contents/MacOS/$ex" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$r/$1-player.log"
