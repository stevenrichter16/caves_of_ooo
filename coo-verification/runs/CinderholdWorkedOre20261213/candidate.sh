#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/CinderholdWorkedOre20261213"
source Tools/CloneVerification/env.sh
for ((attempt=0;attempt<25;attempt++)); do
  if n=$(coo_need_clone clone3 2>/dev/null); then break; fi
  sleep 2
done
n=$(coo_need_clone clone3)
for f in Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs Assets/Scripts/Gameplay/Tinkering/Mods/MineralInfusionTinkerModification.cs Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs; do cp "$f" "$n/$f"; done
bash "$r/request-build.sh" candidate
bash "$r/request-check.sh" ore-final 'WorkshopQuench;MerchantConsignment;MerchantPickup;RegionalSituation;MineralPreparation;MineralInfusion;EnhancementChoirIron;WeaponMerchant;CampCargo'
