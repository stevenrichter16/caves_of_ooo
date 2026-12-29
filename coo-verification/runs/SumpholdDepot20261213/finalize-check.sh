set -eu
r="$HOME/coo-verification/runs/SumpholdDepot20261213"
for f in Assets/Scripts/Gameplay/World/{RegionalRequestPart,RegionalSituations,RegionalSituationNotes}.cs; do cp "$f" "$HOME/coo-verification/clone4/$f"; done
bash "$r/build.sh" delivery
bash "$r/check.sh" delivery-tests 'RegionalSituation;NativeQuestCue;CarriedStorageTests;HandlingTests;DragRulesTests;PublicCargoStorageTests;MerchantPickupTests'
