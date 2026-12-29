set -eu
m="$HOME/coo-verification/runs/HousingBuild20261217"
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(HousingBuild|CoveredSoilDistinguishesAllStandingKitsFromLooseGear)'
if [[ "$1" = focus* ]];then
filter='(Housing|CampKitVerbs|CampKitReview|HeldFixture|PlacementCheckTests|PackableFixture|InventoryItemGroup|InventoryScreenData|InventoryStack|MovePicker|Hoe|GroundTarget|PourPicker|PourTarget|InventoryAction|Fieldwork|FieldWork|WorldCursor|Hotbar|CampBoxTests|StorageLabel|WorldToolRows|WorldInteractionSystem|WallOcclusion|SaveSystemTests)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -8|cut -c1-233;exit 1;fi
