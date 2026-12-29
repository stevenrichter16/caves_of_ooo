set -eu
source Tools/CloneVerification/env.sh
d=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
for f in Assets/Scripts/Gameplay/{Economy/RentalSystem,Economy/QuartermasterRentalDialogue,Exploration/SecondExplorationServices,Conversations/ConversationActions}.cs; do
 if ! git show "HEAD:$f" | cmp -s - "$d/$f"; then echo "previous clone differs at $f"; exit 2; fi
done
f=Assets/Tests/EditMode/Gameplay/Items/PackedLoanReturnTests.cs
cp "$f" "$d/$f"
cp "$f.meta" "$d/$f.meta"
bash "$r/check.sh" red 'PackedLoanReturnTests'
