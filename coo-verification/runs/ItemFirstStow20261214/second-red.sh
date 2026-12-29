set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/ItemFirstStow20261214"
p="$HOME/coo-verification/runs/PackedLoanReturns20261214"
while [ ! -f "$p/release-candidate-build.log" ] || ! rg -q 'COO_BUILD_RESULT: Succeeded' "$p/release-candidate-build.log" || coo_busy "$COO_CLONES/clone4"; do sleep 2; done
d=$(coo_need_clone clone4)
for f in Assets/Scripts/Presentation/UI/InventoryUI{,.CarriedStorage}.cs; do cmp -s "$f" "$d/$f" || exit 4; done
f=Assets/Tests/EditMode/Presentation/UI/ItemFirstStowTests.cs
cp "$r/ItemFirstStowTests.cs" "$d/$f"; cp "$r/ItemFirstStowTests.cs.meta" "$d/$f.meta"
bash "$r/check.sh" red 'SelectedItemStowsDirectlyInItsOnlyCarriedDestination;LabeledMatchingBagsCanBeDistinguishedAndCancelReturnsToTheSameItem;AStaleStorageChoiceCannotMoveTheSelectedItemOrUseAnotherBag;ItemFirstStowRespectsCurrentStorageAndFreightEligibility;ShippedLooseGoodsUseTheSameDepositRuleAsTheirItemFirstMenu'
