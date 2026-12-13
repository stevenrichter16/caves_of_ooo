# Drinking a tonic brewed in a writing ink vial

The traveler paid Tine’s scribe with the ink in a reusable writing vial. Would carrying that empty vial save a trip to buy a flask when the traveler found a ripe seamleaf crop? Brewing accepted the vial, so the traveler had every reason to expect the medicine to work.

## Before the fix

Writing ink vial 14339 had already paid its 25 blots to the scribe. The traveler set a separate liquid flask down in Tine, used the atlas to reach the western allotment outside Morrowfast, walked to the ripe plant and harvested two sprigs and a seed. One sprig and the only carried vial made mending tonic 17123. Examine said the container could not be returned. Pressing Drink kept the same dose and the clock at 18760. The traveler had 40/40 HP and 63 drams. [Original refusal](before.png) · [How the vial was emptied at Tine](../TineMeasuredInk20261201/README.md)

## What changed

The ordinary stock template supplies 25 blots. When someone drinks a tonic bottled in that vessel or uses it to treat a patient, the game now creates the returned shell with capacity 25 and zero liquid. The stock template stays full. Examine and the drinking action use the same rule, including for a tonic already in an older save. Throwing the tonic still shatters the vessel.

Refusing this vial at the brew menu would have taken a useful choice away and left previously bottled medicine stranded. Returning a generic four-unit flask would have traded away the traveler's larger container. A single saved bottle type is enough to recover the right kind and its trade restriction.

## In the updated Mac player

From the same tick 18760 save, Examine named the writing ink vial and explained what throwing would cost. Drinking spent the dose and advanced one turn to 18770. It returned vial 17124, empty with room for 25 units. The traveler was already at full health. Fresh Continue kept 40/40 HP, 63 drams, the vial, one sprig and the seed.

The previous brew still had the remaining sprig selected. Deselecting it and trying to brew without a reagent spent nothing. The traveler selected it again and bottled tonic 17125 in the returned vial. A second fresh Continue kept that mending tonic and the seed. The loose sprig and vial were gone. [Tonic before drinking](dose.png) · [Returned vial](shell.png) · [Exact saved observations](observations.json)

Four native cases failed on the previous code, covering the reader, self-treatment, treating a willing patient and drinking a saved dose. All 359 final selected cases passed. They include full stock created after the return, paid and restricted bottles, replay, invalid templates, brewing, throwing and the measured liquid vessels. An independent reviewer checked the source, rendered screens and both saved outcomes. Actual play used the private Apple M5 standalone player. Patient use was tested natively. All twelve pinned input files matched when checked.
