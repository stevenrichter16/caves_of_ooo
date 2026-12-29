set -eu
source Tools/CloneVerification/env.sh
q="$HOME/coo-verification/runs/StoredProvisions20261214"
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
for i in {1..170}; do if [ -s "$r/final.xml" ] && ! coo_busy "$COO_CLONES/clone4"; then break;fi;sleep 1;done
d=$(coo_need_clone clone4)
[ -s "$r/final.xml" ]
f=Assets/Tests/EditMode/Presentation/UI/StoredFoodLedgerTests.cs
cp "$f" "$d/$f"
cp "$f.meta" "$d/$f.meta"
bash "$q/check.sh" red 'AnExpandedCarriedStorageRowEatsOneExactFoodAndQueuesOneAction;EveryNamedAdmittedFoodPartCanBeEatenInAllThreeCarriedStorageForms;AnInterruptedStoredServingRetainsFoodAndIndependentChangesWithoutHealingOrTime;ReservedFoodAndUnrelatedRemediesDoNotGainAnEatRow'
