#!/bin/bash
set -eu
cd "$(dirname "$0")"
runproof(){
 key="$1"
 shift
 echo "Checking $key"
 python3 -u "$@" >"$key.log" 2>&1 || { tail -8 "$key.log" | cut -c1-200; return 1; }
 tail -1 "$key.log" | cut -c1-190
}
case "$1" in
walk) runproof walkproof walkproof.py ;;
haul) runproof final-haul basketplay.py carry final-haul
runproof final-back basketplay.py recover final-back final-haul-walked
runproof final-open basketplay.py alternative final-open ;;
coin) runproof marsh2 coinplay.py travelcoins marsh2
runproof wallet2 coinplay.py collect wallet2 marsh2-picked
runproof return2 coinplay.py revisitcoins return2 wallet2-collected
runproof direct2 coinplay.py groundcoins direct2 marsh2-beside ;;
save) runproof compat compat.py ;;
esac
