# Read and use Sella's dressing bench

The first screen shows how to commission a dressing, its usefulness
against ordinary poison and bleeding together, and its cost of one
sumpsieve pad, one knotflax cord and two drams. The damaged bench shows
its real bracing bill and the direction to the abandoned cutting works.
Details explain when to use a plain pad or bandage and preserve the
original description.

[Examine with no cord](01-missing-cord-overview.png) · [Disabled action](02-missing-cord-menu.png) · [Bracing requirements](03-bracing-requirements.png) · [Sella makes the dressing](04-prepared-in-play.png)

## Native play

The same earlier [Sella trial](../SellaStillPads20261127/README.md)
provided the exact ready bench and its pre-bracing backup. On the
ready branch at tick 6950 the player had a spare pad and three drams
but no cord. Before the change the menu still enabled Prepare dressing.
Afterward both readers named the missing cord. Opening Details,
returning and trying Prepare left the tick, stock and both purses
unchanged.

In the earlier backup the traveler still carried the two grown pads,
four reclaimed timbers, one cord and five drams. Ordinary movement
reached the bench. Examine left the damaged state unchanged. The
player braced the original bench with two timber and paid Sella
two drams, one pad and one cord. The player kept one spare pad and
one field dressing. Fresh Continue at tick 6940 retained the same
dressing, repaired bench and Sella with two drams. The replay added
no materials or money.

## Checks

Nine reader and menu cases went red against the old implementation.
The final targeted run passed 295 of 296 cases. The remaining case
reports two unmodeled Peat Works blueprints, `AbandonedFieldWorkRig`
and `PeatWorksStillCase`. The matched no-change comparison at main
`8dfd7af9a` reports the same named case and message. Independent review
checked source and native screenshots and receipts. This change was
verified in the Editor. The Mac package is from the prior milestone.

[Exact play, regression and preservation receipts](observations.json)
