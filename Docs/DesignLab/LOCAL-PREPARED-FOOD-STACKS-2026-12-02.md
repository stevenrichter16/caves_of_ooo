# Local follow-up: prepared-food stack identity

Registered before execution against local `19118a221`. No Unity or publication.
The earlier native stack audit independently reproduced a missing PreparedFood
field comparison; its historical failure remains intact. This bounded follow-up
checks that recorded defect on current source and its actual inventory effect.

TonicPart.PreparedFood controls Eat versus Drink/Apply, throwable payload
eligibility and dehydration relief. StackPayloadIdentity compares every other
Tonic field but omits this one. Prediction: same-blueprint/name items differing
only in this authored/saved flag can merge, replacing the incoming behavior
with whichever stack arrived first. Probe both insertion orders, actual item
consumption and saved inventory graphs, plus equal-state and actual brewed-food
controls. Deliberately edited flags are controlled compatibility stimuli, not
proof that current ordinary recipes naturally generate a collision.

If reproduced, compare the missing field in the shared payload identity only.
Do not alter recipes, tonic behavior, raw legacy saves, direct quantity-operation
contracts or the historical evidence. Retain original source as a compiled
mutation and run existing stack, brewing and food regression selections. Native
play and independent review remain unavailable under the current constraints.

## Outcome

The current baseline reproduced the historical field omission: 74 existing
stack tests passed, one failed on TonicPart.PreparedFood. Nine new integration
cases brought the pre-fix result to 77 passes / 7 failures. Both insertion orders
collapsed different delivery modes in inventories, containers and saved packs.
The equal-mode split/reload/remerge and real two-brew Food controls passed.

The shared identity now compares PreparedFood alongside the other tonic fields.
All 84 focused cases pass. Final tests use the actual inventory action menu and
command dispatch: food remains Eat, a drink remains Drink, each heals and spends
one unit, and only the drink relieves one dehydration stack. The original RED
used direct ApplyTo after transfer; that test snapshot is retained. A compiled
original-comparator mutation against the stronger final tests reproduced the
same seven failing case names.

Final compatible combined selection: 538 passed, zero failures/skips. This
includes the earlier 418-case hearing/world/AI selection, stack identity,
prepared-food integration, brew stacking/batches, thrown tonics and tonic
readers. Counts overlap; no full-suite claim. The two broader BrewingService
and BrewingAdversarial suites require Unity LogAssert/LogType and were excluded.
A first attempt to exclude them exposed a shared fixture-helper dependency;
the existing GiveEmptyBrewFlasks method was copied verbatim into the scratch
runner, with source/method hashes, to retain the independent compatible suites.
No native assertions were stubbed into passing tests.

One command was accidentally launched after a failed expanded build and ran the
older assembly. Its receipt is explicitly INVALID and excluded from qualification.
Both failed compiler logs and that invalid run remain in the archive. Subsequent
build/test commands are exit-gated. The restored final build and 538-case run
both succeeded after mutation removal.

[Evidence and reproduction](evidence/2026-12-02-prepared-food-stacks/README.md).
No current recipe collision frequency, native gameplay, migration, independent
review or performance claim. Raw authored/saved flag differences are deliberate
stimuli; real repeated food preparation remains the positive control. Historical
native failures and previous lab receipts have not been rewritten. No Unity or
publication occurred.

## Throw-lifecycle extension: registered before execution

At local `639c2a9f7`, add two saved-inventory cases with reversed insertion order.
Actually throw the prepared food near a wounded actor, then the liquid dose at
that actor. Predict that food lands unchanged and can be picked up, while the
liquid heals once and is consumed with no ground unit. Run the existing complete
ThrowLifecycle suite alongside these cases. Do not infer this outcome solely
from HasThrowablePayload or menu text. No new production change is proposed.

The extension passed both real-throw cases and 28 compatible existing lifecycle
cases (39/39 including the other nine food tests). Two lifecycle save tests
require NewGameSaveFixture, whose containing suite depends on native UI/test
apis; the complete suite could not compile in this runner. A scratch copy omits
only those two named methods and preserves all other source bytes. The archive
pins original and selected source hashes and omitted method hashes. Neither
those cases nor any native UI behavior are counted. No fake fixture replaces
their assertions, and the failed initial compile remains visible.

Food lands as one unchanged, recoverable unit and does not splash its healing
effect; the liquid dose heals the target once, reaches zero quantity, and leaves
no ground unit. Both behaviors survive token-graph reload and either insertion
order. Compiled original stack identity fails 9 of 86 focused cases, including
the two new throws. Restored combined selection passes 568/568, zero skips.
These overlap the earlier receipts and add no production change. The new
`delivery-throw-*` archive/manifest pins this later test snapshot separately
from the historical `core-receipts.tar.gz` 538-case checkpoint.
