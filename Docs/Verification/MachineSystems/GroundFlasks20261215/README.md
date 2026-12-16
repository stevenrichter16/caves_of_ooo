# Which flask did I leave here?

At a stop by two steam vents, a traveler left two flasks on the grass. Each held 1/12. One held water and the other held heat-proofing. In the pack the traveler had marked the first Garden water and the second cyan. Both G and Everything here offered two rows that just said “liquid flask”.

Taking everything and sorting it later works if the pack has room. Opening Details for every bottle is also possible. The smaller change is to show the contents and personal mark where the traveler actually chooses a bottle. Keep the exact selection and leave the rest where it is.

![G shows what each flask holds and how full it is.](1-two-flasks.png)
![Everything here lists the same bottles in the opposite order. The marks follow the flasks.](2-choices.png)
![The selected flask still says heat-proofing before you take it.](3-chosen-coat.png)
![Garden water remains where you left it.](4-water-left.png)

## Play at the vents

* At (15,15) in Overworld.10.11.0, the same save at tick 3650 put water in flask 2734 and heat-proofing in flask 2735. Canceling either menu kept both exact flasks on the ground, the clock at 3650 and health at 343/400.
* G put Garden water first. C then period then Everything here put the cyan bottle first. The original order for each menu stayed intact. Following the cyan mark in either branch took only 2735 and advanced to tick 3660. The menu for the remaining bottle showed 1/12 water and Garden water.
* A fresh Continue from the G branch kept 2735 in the pack and 2734 on the ground. G picked up the last bottle directly at 3670. All fourteen original flask readings, the seven fruits and both vent supplies matched the state before the drops.
* On a separate branch, dropping empty bottle 2235 added a third choice labeled empty in both menus. The two marked bottles kept their actual contents.

## What is covered

The same rows handle liquid flasks, tonic flasks, clay flasks, writing ink vials, greybladder cups, waterskins, drawgourd shells, sunbladder shells and raingourd cups. Water-only vessels show their fill. Other vessels show their known liquid and fill, or whether they are empty. An unrecognized liquid or an impossible level gives no usable reading. The base item name and save format stay unchanged. The pile heading still repeats “liquid flask”. The rows and the selected object carry the detail.

Four new tests failed before the fix. The focused field run passed 896 of 897, including the four new cases. The one failure also reproduced on unmodified 7b239488e. The draw-point test was asking for stock through a generic description with no viewer. The stock reader already requires an adjacent viewer and a visible, explored source. The test now checks the empty message after drawing, the exact supply after rolling back, and that the generic, viewerless, hidden and unexplored cases disclose no stock. No draw-point runtime change. The follow-up passed all 181 tests. There were 956 distinct passing cases across the two runs, with 122 in common.

The collection tests cover both marks, the filled and empty cases, invalid contents, plain items, hidden and displaced items, a locked and accessible crate and every authored vessel type. The live checks cover the current keyboard pickup screen. Both pickup layouts use the same names. The older 37-character list may shorten a long mark after the contents. The chest comparison was native only.

Private GameBootstrap Mac player on Apple M5, Unity 6000.3.4f1, using the supplied Workshop loadout. The private build succeeded with four warnings. A separate Continue and resave of an isolated traveler copy matched tick 24337, position (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, 32 carried entries and three tracked temper effects. All four original save hashes matched. No whole-suite run, hardware benchmark or new public release.

See gallery sheet 85, the original loose.log in ~/coo-verification/runs/ProofingFlask20261215, and field.xml, original.xml, proof.xml, proof-g.log, proof-c.log, proof-back.log, plain.log and proof-compat.log in ~/coo-verification/runs/GroundFlasks20261215. The draw-point fixture correction has native evidence only. The different ordering in the two menus is a reason to identify an item by what the player can recognize about it instead of its position.

Independent design, source and recorded gameplay reviews found no remaining blocker. The keyboard checks did not exercise Take all, a full pack or controller navigation.
