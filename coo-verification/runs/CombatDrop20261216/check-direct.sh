set -eu
r="$HOME/coo-verification/runs/CombatDrop20261216"
test ! -f "$r/direct.xml"
arg="$(cat "$r/first-filter"|tr -d ')')|DirectedMeleeTargetingTests|SavedPartContractTests|VaultCursorInputTests|GameAuditQuantityRefresh|GameAuditEquipmentAdversarialTests|ThrowCursorInputTests|BodySerialization|InventoryLedgerInteractionTests|GameAuditPositivePayment|StackingRegressionTests|EquipmentComparisonAdversarialTests|GameAuditEquipmentLifecycleTests|InventoryTransactionTests|InventoryTransferTests|InventoryTransferAdversarialTests|DropPartialCommand|Wsp84SkillSystem|NaturalWeaponFactoryTests)"
echo "$arg" >"$r/direct-filter"
bash "$r/check.sh" direct "$arg" >"$r/direct-summary" 2>&1 || :
head -6 "$r/direct-summary"|cut -c1-180
python3 "$r/check-broad.py" |tee "$r/broad-comparison.txt"
