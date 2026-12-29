#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/CareVessel20261213"
for f in Assets/Resources/Content/Blueprints/Objects.json Assets/Scripts/Gameplay/Items/TonicPart.cs Assets/Scripts/Gameplay/Items/CompanionCareActions.cs Assets/Scripts/Gameplay/Exploration/SecondExplorationServices.cs Assets/Tests/EditMode/Gameplay/World/SecondExplorationServicesTests.cs Assets/Tests/EditMode/Gameplay/Items/ItemUtility35CompanionTests.cs; do git show "6d5a66ebb:$f" > "$n/$f"; done
ulimit -n 16384
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$1.xml" -logFile "$r/$1.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$1.xml"
