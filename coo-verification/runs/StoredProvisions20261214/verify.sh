set -eu
source Tools/CloneVerification/env.sh
q="$HOME/coo-verification/runs/StoredProvisions20261214"
for i in {1..240}; do if [ -s "$q/red.xml" ] && ! coo_busy "$COO_CLONES/clone4"; then break;fi;sleep 1;done
[ -s "$q/red.xml" ]
d=$(coo_need_clone clone4)
{
for f in Inventory/CarriedTonicUse.cs Inventory/CarriedTonicUse.cs.meta Inventory/CarriedConsumableUse.cs Inventory/CarriedConsumableUse.cs.meta Inventory/Commands/Actions/PerformInventoryActionCommand.cs Items/GroundFoodEating.cs Items/FoodPart.cs Items/FieldMealPart.cs Items/TonicPart.cs; do echo "Assets/Scripts/Gameplay/$f";done
echo Assets/Scripts/Presentation/UI/InventoryUI.CarriedStorage.cs
echo Assets/Tests/EditMode/Presentation/UI/StoredFoodLedgerTests.cs
echo Assets/Tests/EditMode/Presentation/UI/StoredFoodLedgerTests.cs.meta
} > "$q/owned"
while IFS= read -r f; do
 if [ -f "$f" ]; then cp "$f" "$d/$f";elif [[ "$f" == Assets/Scripts/Gameplay/Inventory/CarriedTonicUse.cs* ]]; then mv "$d/$f" "$q/baseline-$(basename "$f")";else exit 8;fi
done < "$q/owned"
bash "$q/build.sh" stored
bash "$q/check.sh" final 'InventoryLedgerInteractionTests;CarriedStorageTests;StoredTonic;GroundFoodEatingTests;FieldMeal;PreparedMeal;ExpeditionMeal;FoodTests;FoodEating;HealingFood'
