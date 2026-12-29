#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/OccupiedRouteStart20261213"
if [ "$1" = red ]; then
base="$HOME/coo-verification/runs/WorkshopShift20261213/verified-source-9718571e6"
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude 'InitTestScene*' "$base/$d/" "$n/$d/"; done
git diff --name-only 9718571e6 HEAD -- Assets Packages ProjectSettings | while IFS= read -r f; do git show "HEAD:$f" > "$n/$f"; done
fi
for f in Assets/Scripts/Gameplay/World/{PeatWorksClayOrderPart,BookedFreightWalk}.cs Assets/Scripts/Gameplay/Economy/{MerchantPickupHandoff,MerchantPickupSchedule}.cs Assets/Scripts/Gameplay/Economy/MerchantPickupPart.cs Assets/Tests/EditMode/Gameplay/World/PeatWorksStillRecoveryTests.cs Assets/Tests/EditMode/Gameplay/Economy/{MerchantPickupTests,RestoredWorldDeliveryTests}.cs; do cp "$f" "$n/$f"; done
ulimit -n 16384
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$1.xml" -logFile "$r/$1.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$1.xml"
