#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
k="$1";v="$HOME/coo-verification/runs/VillageRepairNews20261214"
for ((i=0;i<180;i++));do
 if [ -f "$v/final.xml" ] && ! coo_busy "$COO_CLONES/clone4" && [ -e "$k/before/weigh-the-choices.png" ];then break;fi
 sleep 1
done
test -f "$v/final.xml"; test -e "$k/before/weigh-the-choices.png"
d=$(coo_need_clone clone4);f=Assets/Scripts/Gameplay/Items/MaterialUseDescription.cs
cp "$f" "$d/$f"
bash "$k/build.sh" cord
bash "$k/check.sh" final 'InventoryDetailsPresentationTests;FishTrapTests;MaterialGuidanceInventoryTests;MaterialGuidanceAdversarialTests;CombatSupplySnareTests;CompatibleRepairMaterialTests;GameAuditCraftingFlowTests;SettlementConversationTests;W1ContentTests;GameAuditHandover'
