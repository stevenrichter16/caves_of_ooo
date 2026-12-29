#!/bin/bash
set -eu
cd "$(dirname "$0")"
python3 recheck.py
for mode in step stay wait back;do python3 relief.py "after-$mode" > "after-$mode.log" 2>&1 || echo "inspect $mode";done
for mode in panacea antidote healthy water open cover venom venomcover;do python3 other.py "$mode" > "$mode.log" 2>&1 || echo "inspect $mode";done
python3 recheck.py
