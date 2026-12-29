#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/VillageOvenHarvest20261213"
c=Assets/Scripts/Gameplay/Items/CookingService.cs
o=Assets/Scripts/Gameplay/Settlements/OvenSitePart.cs
t=Assets/Tests/EditMode/Gameplay/Items/FiniteCookingSourceTests.VillageOven.cs
test ! -e "$n/Assets/Editor/PlayHarnessBuild.cs"
cp "$t" "$n/$t"
git show "0e99027f7:$c" > "$n/$c"
git show "0e99027f7:$o" > "$n/$o"
selection='FiniteCookingSourceTests;VillageOven;OvenQuest;MerchantConsignment;VillageFarmer;ImprovisedCooking;CookingServiceTests'
bash "$r/request-check.sh" baseline-comparable "$selection" || true
cp "$r/CookingService.cs" "$n/$c"
cp "$o" "$n/$o"
bash "$r/request-check.sh" final-comparable "$selection" || true
