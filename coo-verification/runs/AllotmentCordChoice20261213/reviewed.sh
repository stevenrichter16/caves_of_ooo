#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/AllotmentCordChoice20261213"
for ((i=0; i<50; i++)); do
  if ! coo_busy "$COO_CLONES/clone3"; then break; fi
  sleep 2
done
n=$(coo_need_clone clone3)
for f in Assets/Scripts/Gameplay/Repairs/RepairablePart.cs Assets/Tests/EditMode/Gameplay/Repairs/CompatibleRepairMaterialTests.cs Assets/Scripts/Gameplay/Items/MaterialUseDescription.cs Assets/Scripts/Gameplay/World/RepairCultivationSite.cs Assets/Scripts/Gameplay/Entities/ExaminablePart.cs Assets/Tests/EditMode/Gameplay/World/RepairCultivationSiteTests.cs Assets/Tests/EditMode/Gameplay/World/FishTrapTests.cs; do cp "$f" "$n/$f"; done
bash "$r/request-build.sh" reviewed
bash "$r/request-check.sh" reviewed 'CompatibleRepairMaterialTests;MaterialRepairAdversarialTests;PortableEquipmentRepairTests;MachineRigDisabledRowTests;RepairBill;FishTrapTests;RepairCultivationSiteTests;TrapJammingContentTests;CombatSupplySnareTests;MaterialRepairTests;WellSourceConsistency;WellFlask;ExamineDocument;MachineUseGuideTests;SeasonalKnotflax'
