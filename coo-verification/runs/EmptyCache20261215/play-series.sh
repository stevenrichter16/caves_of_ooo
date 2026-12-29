#!/bin/bash
set -eu
r="$1"
python3 "$r/loop.py" walk "$2" > "$r/$2.log" 2>&1
python3 "$r/loop.py" backagain "$2-return" "$2-walked" > "$r/$2-return.log" 2>&1
python3 "$r/loop.py" restore "$2-again" "$2-return-put-back" > "$r/$2-again.log" 2>&1
