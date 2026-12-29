#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/GantryGuestBowl20261213"
for p in Assets/Resources/Content/Data/Concerns/Gantry.json Assets/Scripts/Gameplay/Concerns/{ConcernConversation.MaterialSupply,ConcernConversation,ConcernData,ConcernRegistry}.cs Assets/Tests/EditMode/Gameplay/Concerns/W{1,3}ContentTests.cs; do cp "$p" "$n/$p";done
bash "$r/request-check.sh" bowl-green 'W1ContentTests;W2ContentTests;W3ContentTests;ConcernRegistry;RegionalSituationOptInTests;RegionalSituationTests;ConcernConversation'
python3 -c 'import sys,xml.etree.ElementTree as E;x=E.parse(sys.argv[1]).getroot();assert int(x.get("total"))>30 and x.get("failed")=="0"' "$r/bowl-green.xml"
bash "$r/request-build.sh" bowl-candidate
python3 "$r/play-bowl.py"
