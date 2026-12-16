# What blocked the step?

A stalagmite on the Ginmere floor used to give only “Type Object” when examined. Now the visible obstacle explains that it blocks movement on foot. This lets a traveler plan a turn without guessing which object is in the way.

The sentence appears in quick and full world readings when the subject has no other explanatory text. The check uses only the selected object's current blocking tag or solid body. It cannot borrow a hidden neighbor's collision. Reading the object leaves authored text, stored data and movement unchanged. A bypass, a way to break through and the presence of ore are separate questions.

## On the Ginmere floor

The private Mac player walked nine steps from the earlier nest approach to (44,17) on tick 2760 in Overworld.2.7.2. The stalagmite at (43,17) blocked west. C west and Examine showed only its type. A nearby sandstone wall named the material and displayed 30/30 structure. The ore cache offered Open and described the fragments inside.

Using that earlier save, Examine now explains the obstruction. Back and an attempted step west left the player at (44,17), tick 2760 and 40/40 HP. A fresh Continue kept the explanation. Walking north and then west reached (43,16) at tick 2780. Reading the spire from the north was free. Walking on to the wall verified its original text and structure remained visible.

![Before the change, Examine gave only the type of object.](1-spire.png)
![After Continue, the spire explains why the traveler had to go around.](2-from-north.png)
![The sandstone wall keeps its own description and structure rating.](3-wall.png)

## Boundaries

All 384 focused EditMode cases passed. The coverage includes the stalagmite, the broken capacitor, the hollow stump and each of the four compass stones. The comparison set includes walls, an oil recovery tray, a rock, rubble and an ore cache. The reader reports only the physical obstruction, without identifying hidden contents.

The original real stalagmite and the two synthetic blocking forms failed to report the obstruction before the change. A hidden neighboring blocker, a changing tag or physical state, invisibility, an open door, a takeable object and custom saved descriptions are among the controls. A narrow inspection message avoids creating another source of ore or promising a path through the terrain.

Independent design, source and recorded gameplay reviews found no blocker. An isolated traveler copy continued and saved with tick 24337, 11/43 HP, 705 drams, the same 32 inventory entries and the three tracked effects. Four original save hashes matched. Private GameBootstrap with keyboard input only. The build reported four warnings. No special movement, physical controller, performance, Intel, public release or full regression claim. Evidence is in `~/coo-verification/runs/CaveObstacle20261215`, the preceding `UnderfootGather20261215/cavern.log` and gallery sheet 97.
