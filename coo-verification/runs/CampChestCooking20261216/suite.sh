set -eu
m=$HOME/coo-verification/runs/CampChestCooking20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(WorksiteBoxProcessingTests)'
if [[ "$1" != *red ]];then
 filter='(WorksiteBoxProcessingTests|FiniteCooking|DensityCooking|SpreadCooking|CampBoxTests|WorldToolRowsTests|WorldToolFamilyRowsTests|CampHearthTests|LiquidHearthFuelTests|FiniteHearthCoolingTests|CampHearthRestTests|ContainerPartTests|StorageLabel|InventoryTransactionTests|SaveSystemTests|SavedPartContractTests|GuidedLesson|SupperAtSill|MaterialProcessReceipt|StoredHearth|WorldInteractionSystemTests|CampKitTests|GroundFoodEatingTests|CarriedStorage|CarriedFood|CarriedMedicine|CarriedBottle|BasketPickup|StoredFood)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -6|cut -c1-211;exit 1;fi
