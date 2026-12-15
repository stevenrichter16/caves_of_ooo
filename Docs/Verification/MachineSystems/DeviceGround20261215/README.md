# Clear ground beside the fire

On a workshop visit the pack and C offered to lay a hush strip on a burning campfire. Choosing it put the strip under the fire. On another branch the player could build a free unlit fire on top of a strip. The hearth and the strip were both marked as terrain.

## Which ground should work?

A cold fireplace still occupies its square. Basing the decision on heat would let a player hide a strip by relighting the fire. Banning every layered surface would rule out ordinary roads. Check the physical occupants instead. The player can walk over a strip, recover it, and use that ground for a fire. There is no new setup step or cost. If taking up an old strip required moving a fire, or using the road required clearing its surface, this rule would be too broad.

## Native evidence

* Field campfires, ordinary campfires, spread cooking coals and camp hearths were each tested empty, fueled and hot. Both menus use the same rule for a hush strip, a knotflax snare and a loaded spring trap. Coverage includes frost lichen, fire-moss and spark-root loads, a second footprint cell, and the original kit when a choice goes stale or an action listener changes the ground. Layered road and grass with water, oil or brine remained usable.
* The expanded baseline had 20 failures and 233 passing controls. After the first correction all 253 passed. Independent source review caught a later conflict when setting down a packed hearth. The first attempt at a test used an inaccessible field. After correcting the assertion both new tests failed on the existing behavior. Set Down and Make Camp now preserve the strip that arrived and return the exact kits. Move already rechecked placement. The reviewer confirmed the correction.
* Unity 6000.3.4f1 on Apple M5, isolated clone4. All 816 cases across 30 focused fixtures passed. No full regression, speed benchmark, Intel run or new public build.

## Private Mac play

These are GameBootstrap controls on a workshop save with supplied gear, extra health and carrying capacity. All comparisons start from the same (15,15) at tick 4280 in Overworld.10.11.0 or a named branch from it.

* [The pack](01-pack.png) offered west for the strip and the loaded spring trap. The lit southern fire and the cold eastern one were absent. C offered the two items on grass and neither on the fires. Backing out left the original five strips and the clock unchanged.
* Laying a strip west from the pack or from C took one action and reduced stack 2136 to four. [On the strip](02-strip.png) a player could still pour or take it up. In the pack branch a step west and C underfoot restored five at 4310. In the other branch taking it up from beside it restored five at 4300.
* A pre-change save with a strip on grass previously allowed an overlapping fire. With this change, taking up the strip restored [both choices on the same square](03-grass.png). Building there put unlit campfire 2741 on the grass at 4310. No device remained there.
* Continue from a real pre-change [overlap](04-older-save.png) at 4290. C south, Everything here, Hush strip, Take up returned the fifth strip. Fire 2737 remained at (15,16) with 7.5 fuel at 4300. No migration or automatic removal.

The live placements used hush strips. Cord, other loads, alternate hearth types and interrupted transactions were checked in native tests. No claim about sound suppression. Checking placement in both orders caught a real second entrance to the same bug.

## Save compatibility

A private copy of the traveler's save passed Continue and a fresh save at tick 24337 in Overworld.16.2.0, (73,8). HP 11/43, 705 drams, the same 32 carried entries by identity, type and count, and the same three recorded temper effects. Four hashes matched the original files. The public app was left alone.

Local evidence is in `~/coo-verification/runs/DeviceGround20261215`. See expanded.xml, latebaseline.xml, final.xml, final-build.log, devices.log, west.log, reverse.log, old-west.log, pickup.log and trip-save-compatibility.json. The matching earlier visits are in `../PackCoals20261215` and the common starting point is `../PackFuel20261215/b-other-spent`.

## Roadside water comparison

A separate private visit continued from `../WorldWater20261214/post-portable-done` at 4290 in Overworld.12.9.0. The traveler walked from (40,12) to (22,15), beside a drovers’ trough and a sari-snake. At 4470 the same flask 9873 held four water. C and the pack each drew eight to reach 12/12 at 4480. The snake got a turn in both branches. It missed once and hit for five once. Those two rolls say nothing about the relative safety of the menus. Continue kept the full flask without a refill offer. Drinking directly left the clock at 4470 and the flask at four. No measured thirst benefit is claimed. Neither choice drained the spring. No mechanical fix was needed. The item hint calls the trough a well. See trough.log and filltest.log.

Independent review checked the recorded placements, recovery, travel and the distinction between spending a turn and taking damage. No live snare placement or second personal save was tested.
