set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
while coo_busy "$COO_CLONES/clone4" || [ ! -f "$r/final.xml" ]; do sleep 2; done
d=$(coo_need_clone clone4);c=Assets/Scripts/Gameplay/Economy/RentalSystem.cs
cp "$c" "$d/$c"
while IFS= read -r f; do cmp -s "$f" "$d/$f" || { echo "$f differed"; exit 2; }; done < "$r/owned"
mv "$r/final.xml" "$r/before-wallet-guard.xml"; mv "$r/final.log" "$r/before-wallet-guard.log"
bash "$r/check.sh" final 'PackedLoanReturnTests;Rental;CarriedStorage;SecondExplorationServices;SecondExplorationRetention;SecondExplorationAdversarial;FieldTool;Quartermaster;LibraryStudy'
