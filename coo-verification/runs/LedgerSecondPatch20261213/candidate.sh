#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/LedgerSecondPatch20261213"
for p in Assets/Scripts/Gameplay/{Economy/PlaceDemandPart,Settlements/SettlementManager}.cs Assets/Tests/EditMode/Gameplay/Economy/TimberCampNeedTests.cs; do cp "$p" "$n/$p";done
bash "$r/request-check.sh" final 'TimberCampNeedTests;PlaceDemandTests;PlaceDemandAdversarialTests;TineWeirNeedTests;PlaceSite;WellmeetBallast;SettlementRepairTests'
python3 -c 'import sys,xml.etree.ElementTree as E;x=E.parse(sys.argv[1]).getroot();assert int(x.get("total"))>60 and x.get("failed")=="0"' "$r/final.xml"
bash "$r/request-build.sh" fixed
cd "$r"
python3 -u repair-branch.py final-unread sorter-after-expiry sorter
python3 -u check-buyer.py fixed-continue final-unread-read
python3 -u new-crew.py
python3 -u check-buyer.py confirmed-crew funded-with-stamp
