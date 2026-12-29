#!/bin/bash
set -eu
cd "$(dirname "$0")"
for i in {1..360};do if [ "$(grep -c '4 save hashes match' scenes.log)" -eq 2 ];then break;fi;sleep 1;done
[ "$(grep -c '4 save hashes match' scenes.log)" -eq 2 ]
python3 compare.py > return-cloud.log 2>&1 || echo "inspect cloud"
for w in after-step after-wait return-cloud panacea open cover water;do
  if [ -d "$w-saved" ];then python3 relief.py "check-$w" > "$w-check.log" 2>&1 || echo "inspect check $w";fi
done
python3 live-traveler.py > traveler.log 2>&1
tail -1 traveler.log;python3 recheck.py
