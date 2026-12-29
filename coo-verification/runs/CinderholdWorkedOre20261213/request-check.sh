#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/CinderholdWorkedOre20261213"
for f in Assets/Scripts/Gameplay/Tinkering/Mods/MineralInfusionTinkerModification.cs Assets/Scripts/Gameplay/Preparation/MineralPreparationPart.cs Assets/Scripts/Gameplay/Economy/MerchantStockService.cs Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs; do cp "$f" "$n/$f"; done
ulimit -n 16384
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$1.xml" -logFile "$r/$1.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$1.xml"
