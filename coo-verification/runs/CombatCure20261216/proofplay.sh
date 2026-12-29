#!/bin/bash
set -eu
cd "$(dirname "$0")"
python3 recheck.py
for mode in step stay wait back;do python3 relief.py "proof-$mode" > "proof-$mode.log" 2>&1 || echo "inspect $mode";done
for mode in open cover panacea antidote healthy water;do
 python3 other.py "proof-$mode" > "proof-$mode.log" 2>&1 || echo "inspect $mode"
done
python3 proofcloud.py > proof-cloud.log 2>&1 || echo "inspect cloud"
for w in proof-step proof-wait proof-cloud proof-panacea proof-open proof-cover proof-water;do
 if [ -d "$w-saved" ];then python3 relief.py "check-$w" > "$w-check.log" 2>&1 || echo "inspect check $w";fi
done
python3 live-traveler.py > traveler.log 2>&1
tail -1 traveler.log;python3 recheck.py
