#!/bin/bash
# Send a line of commands to the running player and print its readout.
#   keys.sh "tap C; wait 2.0; rep 3 S; shot arrival"
# Commands: tap <Key>...  rep <n> <Key>  wait <seconds>  shot <name>  quit
#   COO_KEYS  the command/state folder (default /tmp/coo-playharness-keys)
set -u
D="${COO_KEYS:-/tmp/coo-playharness-keys}"
n=$(ls "$D"/done.* 2>/dev/null | wc -l | tr -d ' ')
echo "$1" | tr ';' '\n' | sed 's/^ *//' > "$D/cmd.tmp" && mv "$D/cmd.tmp" "$D/cmd.txt"
for i in $(seq 1 600); do [ "$(ls "$D"/done.* 2>/dev/null | wc -l | tr -d ' ')" -gt "$n" ] && break; sleep 0.1; done
cat "$D/state.txt"
