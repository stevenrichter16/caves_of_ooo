set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
while coo_busy "$COO_CLONES/clone4"; do sleep 2; done
d=$(coo_need_clone clone4)
cmp -s "$r/initial-dialog.cs" "$d/Assets/Scripts/Gameplay/Economy/QuartermasterRentalDialogue.cs"
c=Assets/Tests/EditMode/Gameplay/Items/PackedLoanReturnTests.cs
cp "$c" "$d/$c"
bash "$r/check.sh" quote-red 'BulkReturnKeepsTheSecondLoanWhenTheFirstRefundChangesItsQuote'
