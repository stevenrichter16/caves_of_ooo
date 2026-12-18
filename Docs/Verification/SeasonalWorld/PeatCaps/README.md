# Rain on the cut peat

The Works already have two long strips of cut peat along the water. A traveler
can walk the boards over the southern cut. The equipment shed, the finite
stock at the salvage site and the usable pool must survive for other work.
Use an intact bank as the host. Make weather matter without making the player
stand there during a shower. A damp face produces a mushroom after rain in
Gathering. Some produce a second after more rain. Let someone take one, leave
one, cook one or carry it on. A missed crop leaves no loss or cleanup.

The old seed 2 player walked seven east and four south to 47,16. In three
controlled seasons the same solid face lay immediately south. All four new
tests failed on the unchanged game (capRed2). The menu had no mushroom and
the face reused the very same tile in Flourishing and High Sun.

## What changes

* Only the real Peat Works grow this crop. The game checks for existing cut
  peat at a pool lip during creation and after save hydration. The site is
  already retained. The seed selects a few faces. Picking, looking and
  drawing never inspect a hidden neighboring pool.
* Flourishing produces pale threads. In High Sun they shrivel. After the
  first complete rainy weather window of Gathering, a cap opens. Some faces
  produce a second after the third rainy window. Which ones do so varies by
  year. The game can compute the crop from the current year and at most a
  season of weather. No simulation of every missed day. Dormant patches show
  only a dark trace in Stillness.
* Picking transfers one ordinary mushroom. The bank remembers its picked
  year and count. The action identifies that bank, year and pick number.
  Interrupted actions restore both the existing inventory stack and the
  patch. There is no credit for missed years. Damaged, burning, undisclosed
  and missing banks cannot supply mushrooms. Nothing about the footprint,
  pool volume or access path changes.
* The crop uses one transparent layer over the existing connected bank.
  Day and evening colors share the bank palette. Only ripe caps shed spores.
  The weather check compares stages at a window boundary on visible hosts.
  A pick marks that bank dirty. The underlying broad menu redraw is separate.

## Observed in the Mac player

The baseline and changed player used separate copies of a private older save
from seed 2. These are real inputs in GameBootstrap, with controlled dates
for season comparisons and one staged enemy. The wet ground, dry boardwalk,
mushrooms, fire supplies, cooking and rewards came from the game.

![The same bank before the change and with its first cap](cap-then-now.png)

At tick 20630 the player saw one gold cap and an intact 10 HP bank.
Examine explained how to pick it. The controlled clock then advanced to
22170 during rain. Moving west, east and waiting crossed into 22200. A
second cap appeared as the shower cleared. The first clip joins four
intervals around the weather change and the two picks.

![Rain, the pair and each harvest](caps.gif)

![The available action with the bank intact](cap-choice.png)

The first pick used Enter. F5 saved at 22210. After quitting and choosing
Continue, all 1,017 surveyed entries matched when sorted. The pack held one
mushroom and the bank offered one more. M took that one at 22220. Two
mushrooms stacked, no third pick appeared and Examine described the stubs.

![Two, one after Continue, both taken](cap-states.png)

Eating one healed 3 HP from 34 to 37. From the same spot the player built an
unlit campfire to the north, fed it a salvaged timber and spent one fire-moss
lighting it. Cook took the second mushroom and put one roasted mushroom in
the pack. The next Gathering at 62400 offered only one mushroom here.
A sari-snake staged on the boards to the east took 7 damage from the
traveler's dagger. The bank still had 10 HP.

A separate native test used a second world (64), where the southern face
at 45,17 had two. One freshly picked mushroom went into the box for Ressa.
She collected her paid clay, ate just the offered serving and healed the
missing hit point. The 16 dram payout was unchanged. The other cap remained
on the bank. This buyer interaction was tested in code only.

## Rendering measurements

At 1440 × 900 on the same two-step walk at dusk, both builds ran two full
passes, 1,539 writes per pass, 5,716 reuses and 300 fog cells in two uploads.
The baseline sampled 7.44 ms per pass and the first mushroom build 7.33 ms.
These tiny samples establish no speedup. Both inventory returns still ran
a full pass, averaging 4,399 writes over the three passes including movement.
The dry transition and extra mushroom used one incremental pass over 445
cells with 277 writes and no fog upload. That includes the weather change.
Entering the pick from the action menu still cost a full 6,640 writes,
with no fog upload. The original 120 idle frames, changed 121 and 277 idle
frames with spores moving, and 91 frames after Continue recorded zero
terrain writes and zero fog uploads. The existing ComputeBuffer disposal
warning on player exit remains open.

## A fire beside the bank

Continuing a pre-feature save directly beside the ripe bank matched all
1,017 surveyed entries. Walking into the bank dealt four points of damage.
The mushroom and the pick action disappeared at 6/10 HP. The painted peat
and the boards stayed in place.

While cooking the second mushroom the game drew a red text symbol for a
field campfire. The shared camp catalog now draws the real stone ring, the
iron camp hearth and the bed of cooking coals. Each has separate empty and
fed bodies. A lit body uses six animation frames. It reads the same heat
and fuel check as cooking. Frames are created on first use, shared, and
released with the catalog. An initial playtest caught the text flicker
tinting the stones and the flame red. The Render event now says when a
body supplies its own animation. The original text view keeps its flicker.

![The old symbol and the new fire beside the spent crop](camp-then-now.png)

![Cooking fire after Continue](supper.gif)

The final build loaded the post-cooking save at 22270 with 1,018 matching
surveyed entries. The roasted mushroom was in the pack. All 336 sampled
idle frames during the fire clip had zero terrain writes and fog uploads.
The last fuel went out on the eighteenth wait. Lighting changed and the
renderer performed a full pass with 6,650 writes and zero fog uploads.
One timber caught again in the still-hot coals. Only the field fire
received a foreground playtest. The portable hearth and cooking coals
had native tests for empty, fed, hot, cooled, exhausted, hidden, removed
and disposed art. No changes to the personal app or save.

![Last flame, empty stones, one timber added while hot](fire-states.png)

## Checks and limits

The first full selection, capWorld, passed 1,251 of 1,267. All thirteen
failures reproduced on 95582026c in capControl. Three allocation checks on
the district authority were inconclusive because their positive control
failed. The urn comparison in the Beating, the shared prop lighting check,
and the older 3D model audit of AbandonedFieldWorkRig and PeatWorksStillCase
still fail. They are outside the new crop and fire work.

Ten short-day test cases were updated for the current band length. A
further finite cooking test in capFinal also assumed a 300-tick band.
Only the tests changed for this issue. The final focused capClock run
passed 116/116. Taking the latest result for each parameter case across
capWorld, capFinal and capClock gives 1,311 passes with the three failures
and three inconclusive probes above. The large selection was not repeated
in full after the fire color correction. Saves, clocks, images and results
are private test copies in the SoddenShale20261217 verification run.
