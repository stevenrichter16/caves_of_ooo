#!/bin/bash
set -euo pipefail
r="$HOME/coo-verification/runs/WorkshopShift20261213"
s="$HOME/Library/Application Support/CavesOfOooPlaytests/Caves of Ooo Workshop Shift/Saves"
test -d "$s"
source_save="$1"
player="$HOME/coo-builds/workshop-shift-20261213/${3:-WorkshopQuality}.app/Contents/MacOS/Caves of Ooo Workshop Shift"
test -x "$player"
if [[ "$source_save" != current ]]; then
    test -f "$r/$source_save/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz"
    ditto "$r/$source_save" "$s"
fi
k="$r/$2"
test ! -e "$k/ready"
mkdir -p "$k"
export COO_KEY_DRIVER="$k" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib"
exec "$player" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$r/$2-player.log"
