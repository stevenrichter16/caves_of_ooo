#!/bin/bash
set -e
dir="$HOME/coo-verification/runs/SumpholdQuay20261217"
for i in {1..240}; do
  if ! pgrep -f '^.*/Unity.app/Contents/MacOS/Unity -batchmode -projectPath /Users/steven/coo-verification/clone4 ' >/dev/null && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"; then
    test -f "$dir/$1.xml"
    bash "$dir/build.sh" "$2"
    exit
  fi
  sleep 1
done
exit 1
