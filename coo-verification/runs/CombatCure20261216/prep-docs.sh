#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatCure20261216"
for i in {1..240};do if test -s "$d/retained-summary";then break;fi;sleep 1;done
test -s "$d/retained.xml"
python3 "$d/lookxml.py" retained |head
python3 "$d/doc.py"
git diff --check -- $(cat "$d/all")
git diff --stat -- $(cat "$d/all") |tail -9
git status --short -uall -- $(cat "$d/all") |tail -11
