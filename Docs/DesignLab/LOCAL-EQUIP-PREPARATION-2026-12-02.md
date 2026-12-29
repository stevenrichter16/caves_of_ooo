# Local question: refused equip must retain the current quantity's carry cost

Registered before reproduction against local `3351ee04d`. No Unity or pushing.
Throw and partial-drop now refresh carry cost when clone initialization changes
the source quantity and then refuses. Equip calls the same RemoveOne primitive
but registers its rollback only after that call returns a unit. Its early
refusal/exception path appears to leave the previous quantity's movement penalty.

Prediction: start with three supplied daggers, four carry-penalty units each,
and a separate existing speed penalty. A controlled clone initializer changes
the source count by +2 or -2, then either throws or removes the clone's Stacker.
Equip should refuse without debiting, preserve the new count, and leave carry
penalty at five or one daggers respectively. The current source is predicted to
retain the three-dagger penalty in all four cases. After the refusal, clearing
the callback and retrying should equip exactly one unit normally.

This deliberately exercises extension initialization and public quantity fields,
not a claimed ordinary content occurrence rate. Preserve the independent change;
do not reset the old count or rewrite unrelated speed penalties. Reserve ordinary
successful split-equip controls and a completed independent torch drop during
the failing clone as counterexamples to whole-inventory rollback. Six initial
cases plus one independent-drop case, one compiled old-equip counter-check,
and a compatible adjacent transfer/quantity selection bound this investigation.
If the failure reproduces, prefer a local derived-state refresh over changing
the shared split, equipment planner or rollback semantics.

## Result — narrow refresh correction

All four predicted refusal cases failed: the penalty stayed at 19 (12 from
three daggers plus seven unrelated) instead of 27 or 11 for the actual five
or one daggers. Quantity preservation itself already passed. Both ordinary
equip controls and the independent torch-drop case passed before the change.

Equip now refreshes the current inventory's derived carry penalty in a finally
block around RemoveOne. It verifies that the inventory still belongs to the
actor and remains that actor's current inventory. It does not reset quantities,
register a whole-inventory undo, change split receipts or modify the equipment
planner. Successful normal splits still use their existing debit/rollback path.

| Receipt | Outcome | Scope |
| --- | --- | --- |
| `equip-preparation-red.xml` | 3 pass / 4 fail | Predicted stale carry costs; controls already correct. |
| `equip-preparation-green.xml` | 7 pass | Refusal, exact quantity/custody, unrelated penalty and retry controls. |
| `equip-preparation-mutant.xml` | 3 pass / 4 fail | Compiled original EquipCommand from `3351ee04d` reproduces all four failures. |
| `equip-preparation-final.xml` | 318 pass, zero skips | Compatible adjacent transfer, quantity, stack identity, throw and save cases. |

All builds succeeded before execution. The exact old file is compiled for the
counter-check; no mocked equip implementation substitutes for the command.
The callback uses deliberately changed public quantities, not a measured normal
content frequency. This closes the derived-state inconsistency in that supported
extension boundary, without claiming a new ordinary player exploit.

[Evidence and reproduction](evidence/2026-12-02-equip-preparation/README.md).
Counts overlap and are not a full-suite result. The preceding sound-arrival
allocation failure remains open; it is outside this inventory-focused selection
and was not rerun. Native-dependent test exclusions remain explicitly archived.
No Unity, publication, independent review or native performance acceptance.
Remote head/19 comments have no new guidance; owner HEAD and all 87 captured
tracked files are unchanged. Untracked owner files were not revalidated.
