#!/bin/bash
set -eu
l=$1
for nn in {1..240};do
 if test -s "$l/final-result" && test -s "$l/final-copy.log" && test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile";then break;fi
 sleep 1
done
test -s "$l/final-result";test -s "$l/final-copy.log"; test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 Tools/CloneVerification/summarize.py "$l/final.xml" |head -15|cut -c1-180
python3 - "$l/final.xml" <<'PY'
import xml.etree.ElementTree as ET,sys
r=ET.parse(sys.argv[1]).getroot()
assert r.get("failed")=="0"
PY
python3 "$l/wording.py";git diff --check -- $(cat "$l/owned")
bash "$l/mirror.sh" "$l";bash "$l/build.sh" proof
bash "$l/check.sh" proof '(CampKitVerbsTests|SettlingTrayTests|CampKitReviewTests|HeldFixtureActionTests|WorldToolFamilyRowsTests|PackableFixtureRegistryTests)' > "$l/proof-result";head -12 "$l/proof-result" |cut -c1-202
