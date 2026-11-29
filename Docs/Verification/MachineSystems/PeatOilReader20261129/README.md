# The old oil strainer at a glance

The nearby action menu says how many eligible frog-oil gourds the
player still needs. The full Examine shows the matching count.
The first view explains the two-to-one conversion, one-action time,
free cold work and discarded residue. Details keeps the weight change,
ways to use raw oil, the capped unlit-torch refill and the original
description. The F1 reader also keeps the refill information.

The count and action select the same eligible gourds in the pack.
Execution still uses the exact two quoted items. No count is shown
for a hidden or mismatched owner.

## Regression

The old reader failed the two new presentation checks and passed 53
focused controls. A wider old-code comparison isolated a stale queued
awning announcement in the F1 test and an existing torch re-equip failure.
The F1 fixture now clears its queue before opening the action reader.
The final run passed 479 of 480, including the exact F1 check. The torch
re-equip failure remained identical to the old-code comparison.

## Native Peat Works play

Two earlier earned saves opened beside the original strainer or with
both harvested gourds still in the pack. The empty save showed 0/2 and
named the shortfall in the action menu. The ready traveler walked to
the strainer, read 2/2 on one page, opened Details and returned to the
same first page. Both reads kept the tick, health and pack state.

The action at tick 3320 named gourds 13869 and 13870. One ordinary action
spent both and made lamp oil 16367. Pack weight fell from 25 to 24 lb.
Fresh Continue at tick 3330 kept the exact oil and showed the missing
gourds again. The earlier empty save's log records the prior batch
refueling a torch. The empty screenshot carries startup sidebar values.
The state receipts record the traveler's actual position and health.

[Ready](01-strainer-how-to.png) · [Details](02-strainer-details.png) · [Missing gourds](03-strainer-missing-oil.png) · [Actual recipe](04-strain-earned-oil.png) · [Observed state and test results](observations.json)
