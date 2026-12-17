#!/bin/zsh
# Launch the isolated player with the HID shim and the key driver pointed at a command folder.
#   COO_APP   the built .app                 (required)
#   COO_KEYS  the command/state folder       (default /tmp/coo-playharness-keys)
# Build the shim once:  cc -dynamiclib -o nohid.dylib nohid.c -framework IOKit -framework CoreFoundation
set -u
setopt NULL_GLOB
HERE="${0:A:h}"
: "${COO_APP:?set COO_APP to the built .app}"
KEYS="${COO_KEYS:-/tmp/coo-playharness-keys}"; mkdir -p "$KEYS"
rm -f "$KEYS/ready" "$KEYS/cmd.txt" "$KEYS"/done.*
BIN="$COO_APP/Contents/MacOS/$(basename "$COO_APP" .app)"
[ -x "$BIN" ] || BIN="$(ls "$COO_APP"/Contents/MacOS/* | head -1)"
DYLD_INSERT_LIBRARIES="$HERE/nohid.dylib" COO_KEY_DRIVER="$KEYS" "$BIN" \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 800 > "$KEYS/player.out" 2>&1 &!
player_pid=$!
for i in $(seq 1 30); do [ -f "$KEYS/ready" ] && break; sleep 1; done
if [[ -f "$KEYS/ready" ]]; then
    "$HERE/activate-player.sh" "$player_pid" || echo "Playtest is running. Check window focus." >&2
fi
cat "$KEYS/ready"; echo
