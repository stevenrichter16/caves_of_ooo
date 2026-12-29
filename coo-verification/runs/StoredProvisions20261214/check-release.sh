set -eu
source Tools/CloneVerification/env.sh
q="$HOME/coo-verification/runs/StoredProvisions20261214"
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
for i in {1..600}; do if [ -s "$r/release.xml" ] && ! coo_busy "$COO_CLONES/clone4"; then break;fi;sleep 1;done
[ -s "$r/release.xml" ]
d=$(coo_need_clone clone4)
f=Assets/Tests/EditMode/Presentation/UI/StoredFoodLedgerTests.cs
cp "$f" "$d/$f"
bash "$q/check.sh" release 'InventoryLedgerInteractionTests;CarriedStorageTests;StoredTonic;GroundFoodEatingTests;FieldMeal;PreparedMeal;ExpeditionMeal;FoodTests;FoodEating;HealingFood'
