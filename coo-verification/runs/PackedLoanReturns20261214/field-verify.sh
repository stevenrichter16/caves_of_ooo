set -eu
source Tools/CloneVerification/env.sh
d=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
while IFS= read -r f; do cp "$f" "$d/$f"; done < "$r/owned"
ulimit -n 16384
bash "$r/build.sh" field
bash "$r/check.sh" final 'PackedLoanReturnTests;Rental;CarriedStorage;SecondExplorationServices;SecondExplorationRetention;SecondExplorationAdversarial;FieldTool;Quartermaster;LibraryStudy'
