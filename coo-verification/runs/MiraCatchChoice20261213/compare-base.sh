#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/MiraCatchChoice20261213"
files=(Assets/Scripts/Shared/Utilities/DiceRoller.cs Assets/Scripts/Gameplay/Items/CompanionCareActions.cs Assets/Scripts/Gameplay/Installations/PorterMealCache.cs Assets/Scripts/Gameplay/Inventory/CarriedTonicUse.cs Assets/Tests/EditMode/Gameplay/Economy/MerchantPickupTests.cs Assets/Tests/EditMode/Gameplay/Items/ItemUtility35CompanionTests.cs)
restore() {
 for file in "${files[@]}"; do cp "$PWD/$file" "$n/$file"; done
}
trap restore EXIT
for file in "${files[@]}"; do git show "af9562b7c:$file" > "$n/$file"; done
ulimit -n 16384
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter 'PerchPackAndReaderUseTheSameLegacyOrFiniteReadinessAsTheCookingStation;UnheatedPerchExplainsOptionalCookingAndStillOffersRawEat;PerchShareRefusesUnneededOrRawFood' -testResults "$r/base-reader.xml" -logFile "$r/base-reader.log" >/dev/null 2>&1 || true
python3 Tools/CloneVerification/summarize.py "$r/base-reader.xml"
