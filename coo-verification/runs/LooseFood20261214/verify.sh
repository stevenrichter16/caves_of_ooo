set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/LooseFood20261214"
for i in $(seq 1 75);do if ! coo_busy "$COO_CLONES/clone4";then break;fi;sleep 1;done
d=$(coo_need_clone clone4)
while IFS= read -r f;do cp "$f" "$d/$f";done < "$r/owned"
bash "$r/build.sh" field
bash "$r/check.sh" final 'GroundFoodEatingTests;PreparedMeal;ConnectedKitchen;GameAuditConsumable;GameAuditAcquisition;BrewReagentsCommandTests;SpreadPredatorFeedingTests;LocalGathering;CombatSupplySnareTests;BrewStackingRegressionTests;FoodConsumption;CarriedTonic;InteractKeyPileAndTakeTests'
