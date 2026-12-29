#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/WritingVialReturn20261213"
for p in Assets/Scripts/Data/Blueprints/Blueprint.cs Assets/Resources/Content/Blueprints/Objects.json Assets/Scripts/Gameplay/Items/{LiquidVesselPart,TonicPart,TonicExamineService}.cs; do git show "8515d4f3d:$p" | cmp -s - "$n/$p" || { echo "Different baseline $p";exit 1; };done
for p in Assets/Tests/EditMode/Gameplay/Items/TonicExamineServiceTests.cs Assets/Tests/EditMode/Gameplay/World/SecondExplorationServicesTests.cs; do cp "$p" "$n/$p";done
bash "$r/request-check.sh" vial-red 'WritingInkVialBrewReturnsOneEmptyShellWithoutRefillingAnyInk;SavedDoseWithTheExistingWritingVialBlueprintStillReturnsAnEmptyShell;ASealedRentalVialOrWaterskinCannotBeReturnedByDrinking;TonicExamineServiceTests'
for p in Assets/Scripts/Data/Blueprints/Blueprint.cs Assets/Resources/Content/Blueprints/Objects.json Assets/Scripts/Gameplay/Items/{LiquidVesselPart,TonicPart,TonicExamineService}.cs; do cp "$p" "$n/$p";done
bash "$r/request-check.sh" vial-green 'TonicExamineServiceTests;SecondExplorationServicesTests;DensityLiquidVesselTests;BrewingAdversarialTests;ItemUtility35CompanionTests;ThrowableTonicTests;ThrowPayloadPersistenceTests;WritingInk;CareVessel'
python3 -c 'import xml.etree.ElementTree as E,sys;x=E.parse(sys.argv[1]).getroot();assert int(x.get("total"))>60 and x.get("failed")=="0"' "$r/vial-green.xml"
bash "$r/request-build.sh" vial-final
python3 "$r/play-return.py"
