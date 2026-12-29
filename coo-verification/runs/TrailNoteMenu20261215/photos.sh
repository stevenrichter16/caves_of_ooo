#!/bin/bash
set -eu
cd "$(dirname "$0")"
test -z "$(pgrep -f '^.*/Contents/MacOS/Wellmeet Keeper Field -batchmode' || :)"
python3 recheck.py
python3 -u pictures.py world underfoot > underfoot.log 2>&1
python3 -u pictures.py back remembered underfoot-paid > remembered.log 2>&1
python3 recheck.py
