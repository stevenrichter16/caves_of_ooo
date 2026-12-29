set -eu
m=$HOME/coo-verification/runs/HousingBed20261217
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(WovenBed)'
if [[ "$1" = stock* ]];then filter="(ProvisionerConsignmentTests|MerchantStapleLineTests)";fi
if [[ "$1" = load* ]]; then filter="(BarterScreen|TradeLedgerPresentation|ProvisionerConsignmentTests)";fi
if [[ "$1" = focus* ]];then
filter='(DensityPlayer|RestoredPlace|HearthRest|BiomeRest|FishTrapTests|RecipeResale|GatheredTrap|UseGuide|WorldMenuLayout|InventoryIconSettings|InventoryReadableCategories|FlatPixelWildFauna|CampKitVerbs|HeldFixture|WovenBed|Bedroll|BedReservation|IdleQuery|PackableFixture|ShelterSite|RestSystem|PackRecipe|CraftWith|PreparationRecipe|FurnitureUse|InventoryItemIcon|PlayerBed|RecipeBook|SoddenPreparation|ShelterSketch|CampBox|WorldActionMenu|SaveSystemTests|PeatWorks|FixturePlacement)'
fi
if [[ "$1" = reader* ]];then filter="(WovenBed|RestNamesOnlyADisclosedThreat)";fi
if [[ "$1" = names* ]];then filter='(Shelter(Site|Sketch)Tests|WorksiteBoxProcessing|StorageLabel|WorldActionMenu|PickupUI|HealthOnScreen|WorldInteraction|HeldFixture|WorldMenuLayout|CampBox|CampFireQol)';fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -8|cut -c1-233;exit 1;fi
