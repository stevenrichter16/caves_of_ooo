set -eu
m=$HOME/coo-verification/runs/CampRecipeHints20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(WorksiteBoxProcessingTests)'
if [[ "$1" != *red ]];then
 filter='(InventoryPackRecipesTests|RecipeBookLessonAuditTests|GameAuditCraftingFlowTests|MachineCompositeProcessTests|StackerPartTests|StackIdentity|ConnectedClay|StoredWaterTransferTests|WorksiteBoxProcessingTests|MaterialProcess|AnvilPoint|CampBench|ColdWork|HandSieve|HearthNozzle|HandBellows|CargoSled|SteamCondenser|StoredGrit|DischargeRod|ForgeWork|CampBoxTests|VesselOilTorch|WorldToolRowsTests|WorldToolFamilyRowsTests|CarriedFlaskDrinkingTests|MachineLiquidTransferTests|InventoryTransactionTests|ContainerPartTests|SaveSystemTests|SavedPartContractTests|StoredHearth|RainCollector|LiquidHearthFuel|WorldInteractionSystemTests|CampKitTests|GroundFoodEatingTests|CarriedStorage|CarriedMedicine|CarriedBottle|BasketPickup)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -6|cut -c1-211;exit 1;fi
