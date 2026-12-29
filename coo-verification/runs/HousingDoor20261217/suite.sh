set -eu
m=$HOME/coo-verification/runs/HousingDoor20261217
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter="(HousingDoor|HousingPanel)"
if [[ "$1" == release* || "$1" == focus* ]];then
filter='(HousingDoor|HousingPanel|CampKitVerbs|CampKitReview|HeldFixture|PlacementCheckTests|PackableFixture|PreparationRecipe|CampGuard|FieldSiteAssignmentTests|FiftySecondPreparation|FieldSiteCoverage|CampBoxTests|SavedPartContract|MeleeReach|SaveSystemTests|WorksiteBoxProcessing|WoodenHoe|SalvagedTimber|TinkerRecipe|RecipeBookLessonAudit|GameAuditCraft|CraftWith|InventoryPackRecipes|InventoryTransactionTests|RecipeResale|WallOcclusion|DoorPartTests|LineTargeting|DoorBrace|RouteWorkTools|DensityGeneratedDoor|PackRecipeRequirements|WorldMenuLayout|FlatPixelSharedCamp|GantryComposition|FlatPixelGantry|RangedCombatSystemTests|ProjectilePath|StationQueryParityTests|PackRecipeEffects|DropCommandTests|FieldSiteDefense)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -6|cut -c1-233;exit 1;fi
