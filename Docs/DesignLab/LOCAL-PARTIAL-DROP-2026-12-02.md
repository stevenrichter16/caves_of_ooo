# Local question: partial-drop preparation must preserve independent work

Registered on local `754c7c99a`, before reproduction. No Unity or publication.
DropPartial captures the whole inventory before SplitStack invokes clone Part
initializers. Its receipt treats all changes during that call as its own. An
initializer that completes an unrelated drop and then throws can therefore
cause rollback to reinsert the unrelated item while it remains on the ground.

Prediction: carry three daggers and one torch, then independently drop the torch
while preparing a one-dagger partial drop. After either a clone exception or an
outer-command failure, the torch should remain solely on the ground, the source
should retain three daggers and no dagger clone should remain reachable. A
successful control should retain two daggers and leave one on the ground.
Use actual inventory commands and a deliberately injected Part initializer;
do not claim ordinary failure frequency. If demonstrated, separate preparation
callbacks from the debit receipt and preserve shared split invariants.

After the initial correction passed, source review found a second boundary:
the new ground unit is not claimed by the partial-drop transaction. Register
a fresh test before fixing: another actor attempts actual pickup from the
drop's message callback, with successful and rolled-back outer controls.
It must refuse until settlement, then allow normal pickup. Otherwise rollback
could restore the source quantity while another owner keeps the extracted unit.

## Result — local source/core correction

Both predictions reproduced through the real command executor. The initial
three-case run passed its success control and failed both rollback cases:
the independent torch remained in the world but was reinserted into the pack.
An expanded nine-case run also failed source addition/removal preservation and
accepted an invalid partial split after the source fell to one remaining unit.

`StackerPart.SplitStack` now prepares and validates a clone before applying its
quantity debit. Its public API is unchanged. A small internal prepared value
pins the actual source and clone counters and amount; applying it rechecks
those identities and quantity bounds. DropPartial prepares first, refreshes
current carry cost even when preparation throws, and revalidates actor,
inventory, source counter and placement before capturing its debit receipt.
Independent completed work during initialization therefore stays outside undo.
Quantity, original-clay provenance and existing public split behavior remain
covered by controls. The previous one-unit throw receipt is unchanged.

Self-review found the newly split ground unit lacked a transfer claim. Two
fresh tests reproduced pickup by another actor before the outer transaction
settled. DropPartial now claims that exact clone before debiting or placing it;
the existing transaction machinery releases the claim on success or rollback.
Normal pickup after settlement, including automatic equipment, succeeds.
The final compiled original-source control demonstrates the duplication
directly: after rollback, **four dagger units instead of three**, counting
carried, equipped and ground owners exactly once.

| Receipt | Outcome | Interpretation |
| --- | --- | --- |
| `partial-drop-red.xml` | 1 pass / 2 fail | Independent completed drop restored incorrectly. |
| `partial-drop-expanded-red.xml` | 4 pass / 5 fail | Adds source quantity and valid clay controls. |
| `partial-drop-green.xml` | 97 pass | First preparation correction with quantity/throw regressions. |
| `partial-drop-custody-red.xml` | 9 pass / 2 fail | Fresh clone can be picked up before settlement. |
| `partial-drop-custody-green.xml` | 73 pass / 2 fixture failures | Pickup automatically equips; test wrongly expected carried custody. |
| `partial-drop-mutant.xml` | 4 pass / 7 fail | Earlier counter-check, with equipped units omitted from one total. |
| `partial-drop-final.xml` | 800 pass | Earlier snapshot before correcting that total. |
| `partial-drop-qualified-mutant.xml` | 4 pass / 7 fail | Final tests against compiled original source pair; 3 → 4 duplication. |
| `partial-drop-qualified.xml` | 800 pass, zero skips | Final source and corrected tests. |

Counts overlap. The two fixture assumptions about auto-equipped pickups were
corrected in tests, without changing production pickup behavior. Earlier test
sources and all receipts are retained; the final two rows are authoritative.
No tests ran after a failed build. The transfer regression selection omits
exactly two native TradeUI cases in scratch; no original test was edited.

## Evidence and limits

[Archive and reproduction](evidence/2026-12-02-partial-drop/README.md).
The 11 new cases use actual commands, deliberate initializer/message callbacks,
real custody checks, movement penalty, finite quantity, clay provenance and
successful post-settlement pickup/retry. These establish transaction behavior
under the stated stimuli, not ordinary failure frequency or native UI outcomes.
This does not redesign whole-item dropping, equipment rollback, arbitrary
forced custody edits, or the general InventoryTransferSnapshot contract.

Self-review covered initialization versus debit boundaries, source/clone Part
identity, changed quantity bounds, reverse rollback, nested item claims,
derived carry cost and clay conservation. Native testing, profiling and an
independent review remain pending. The same plain-.NET stubs and deterministic
hash substitutions apply; there is no Unity seed-parity claim. Prior native
fixture exclusions remain documented, and the original trade UI cases remain
unexecuted. No Unity or publication.

At this checkpoint remote head remained `8cedd088c188108cc0daaab956fedd89bfb0ca86`,
with 19 issue #14 comments and no additions after `7354075966`. Owner HEAD and
all 87 captured tracked file hashes matched; preexisting untracked entries were
not revalidated. Reviewer guidance and the accepted flagship/interface scope
remain unchanged. Continue bounded source review within the existing systems.
