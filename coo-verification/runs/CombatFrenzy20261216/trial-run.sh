#!/bin/bash
set -eu
cd "$(dirname "$0")"
for i in {1..210}; do if grep -q 'COO_BUILD_RESULT: Succeeded' run-green.log;then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' run-green.log
python3 recheck.py
function play_case() {
 local prog="$1" name="$2";shift 2
 python3 "$prog.py" "$name" "$@" >"$name.log" 2>&1 && tail -1 "$name.log"|cut -c1-122 || { echo "INSPECT $name";tail -4 "$name.log"|cut -c1-180; }
}
for m in normal wait;do play_case playf "after-$m" "$m";done
for m in veto warm hibernate mouse pad;do play_case probe "after-$m" "$m";done
for m in missing npc-close npc-wall npc-open other;do play_case playf "after-$m" "$m";done
for m in before-normal after-normal;do play_case playf "from-$m" normal "$m-saved";done
for m in normal-end wait-end npc-close-saved npc-wall-saved;do play_case playf "$m-check" normal "after-$m";done
python3 live-traveler.py > traveler.log 2>&1
tail -1 traveler.log;python3 recheck.py
