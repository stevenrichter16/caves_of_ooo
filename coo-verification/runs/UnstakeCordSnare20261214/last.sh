#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/UnstakeCordSnare20261214"
for i in $(seq 1 180);do if test -e "$r/final.xml" && ! coo_busy "$COO_CLONES/clone4";then break;fi;sleep 1;done
d=$(coo_need_clone clone4)
f=Assets/Tests/EditMode/Gameplay/Items/CombatSupplySnareTests.cs
cp "$f" "$d/$f"
bash "$r/check.sh" rollback-red FailedPlacementRefundsOnlyThePaidCoilAfterAnObserverConsumesTheRemainingStack
while IFS= read -r f;do cp "$f" "$d/$f";done < "$r/owned"
bash "$r/build.sh" reviewed
bash "$r/check.sh" reviewed "CombatSupplySnareTests;SpringTrapRecoveryTests;FishTrapTests;SpringTrapTests;TrapJammingContentTests;GameAuditStackIdentity;InventoryDetailsPresentationTests;MaterialGuidanceInventoryTests;MaterialGuidanceAdversarialTests;GameAuditCraftingFlowTests;W1ContentTests"
