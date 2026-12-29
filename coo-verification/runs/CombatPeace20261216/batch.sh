#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatPeace20261216"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" "$1" "$(cat "$d/filters")" > "$d/$1-summary" 2>&1 || :
head -7 "$d/$1-summary"|cut -c1-172
if ! test -f "$d/$1.xml";then rg 'error CS' "$d/$1.log"|head -3 |cut -c1-175;exit 1;fi
python3 - "$d/$1.xml" <<'PY'
import sys,xml.etree.ElementTree as T
r=T.parse(sys.argv[1]).getroot()
assert int(r.attrib['passed'])>300 and r.attrib['failed']=='0',r.attrib
PY
bash "$d/build.sh" "$1" || { rg 'error CS|BuildFailed' "$d/$1-build.log"|head -6|cut -c1-150;exit 1; }
