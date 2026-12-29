set -eu
source Tools/CloneVerification/env.sh
d=$(coo_need_clone clone4);r="$HOME/coo-verification/runs/ItemFirstStow20261214"
while IFS= read -r f; do cp "$f" "$d/$f"; done < "$r/owned"
bash "$r/build.sh" stow
bash "$r/check.sh" final 'InventoryLedgerInteractionTests;CarriedStorageTests;PackedLoanReturnTests;StoredTonicLedgerTests;StorageLabels'
