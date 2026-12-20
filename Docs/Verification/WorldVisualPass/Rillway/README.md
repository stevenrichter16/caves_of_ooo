# Rillway · a river crossing and two crofts

The comparisons use the isolated desktop player at normal zoom, seed 65, with the same 1440 × 900 canvas and controlled daylight. [Watch the isolated player](Rillway.mp4) in cropped views of those frames. The camera and clock were set for comparison. Starts between walks were staged. Steps, harvesting, throws and liquid transfers use game actions. The river pair shows the player on the same coordinates at different heights after a short walk. The top of each comparison is the earlier version.

## Fallow ground · (7,2)

![The same western gate with and without the hairpin](gate.png)

The lane used to turn into an empty field and come back through the same gap. The failing ground test found two crossings of that break. On fresh noncircuit crofts, detect that repeated crossing and join the real carriage stops. Keep a store as a branch if present. The purposeful circuits around stands have their own rule. The gate fix preceded the upper work. All 38 focused ground tests passed and the isolated player showed the shorter route. Ignoring generated IDs, 2,164 visible Fallow rows and 1,909 visible River Meadow rows matched before and after the ground change. The surveys count occupants and coatings. The pictures show the change to the path markings.

## River Meadow · (12,1)

![Before and after at the river](river.png)

The farm door, the farmer, the farmer’s chest and the wickrush stay at ground level. The western landing has a timber span over water and reeds. The high path continues east across a low opening to the rushes, past the spring and over the lane beside the farmhouse. The three flights are at (6,22), (7,14) and (26,16). There is no second walkable rise. The low lane and reed bed can still be reached without climbing.

The raised pool at (17,17) supplies the existing river at (17,18). It starts with six drams and transfers one every twelve local turns while both ends are clear and unfrozen. The animation follows the same visibility and liquid checks as other stream outlets. No lower pool is placed under the solid bank.

## Fallow upper routes · (7,2)

![The tree belt and fruit stand](orchard.png)

![The hive walk, with a separate ground hive](hives.png)

The western stand follows an existing belt of trees. Its stairs are at (7,9), (9,11) and (15,6). On the other side of the lane the keeper’s walk crosses two living hedge cells to the low hive, berries, steam and cave. The three flights at (44,17), (47,22) and (54,17) belong to this crossing. Both areas have their own supplies. The chamber below the cave and the upper walk are separate destinations.

## Results on foot

* Took the eastern stairs from the farm, crossed the river and climbed down to the west. A magpie blocked the low way at (21,17). A step east let the player walk underneath at x22. Walked the third flight both ways at (7,14).
* After Continue, picked up the empty waterskin, filled it with three drams and checked the river. One had flowed down already, leaving two at the source. After more turns including two accidental hits on the farmhouse wall, the bed held three, the skin held three and the upper source held zero. The outlet and impact disappeared. This was a private save.
* At the apiary, harvested one honeycomb, walked east, then around the vents to the visible stairs at (58,16). Walked the south flight both ways. At the stand, picked wild berries, went east and returned over the hedge via the west stairs.
* A sari-snake **added for pursuit** at (5,9) took two damage from a thrown dagger and followed up the stairs to (9,8) behind the player at (9,6). The low viper also fought a wayfaring merchant during the walk. Check merchant survival in future samples.

![The flowing pool, then the empty lip after taking and transferring water](flow.png)

![Harvest removes the high hive and leaves the path open](harvest.png)

## Coverage and limits

Of 36 eligible ordinary sites on seeds 1, 17, 64, 65 and 777, 12 had earlier upper routes. One of 19 river sites and two of 17 Fallow sites gained these routes. All three new fits were on seed 65. In addition to the two played addresses, (4,10) has a single 42-cell walk checked in tests. The 21 remaining flat candidates need different plans. The other two have 68 and 83 upper cells respectively. Early attempts sealed low ground behind the reeds and in the hive enclosure. Opening the reed passage and narrowing the landing recovered it.

The stair tests walk all nine flights in both directions, guard support removal, leave alternate routes when a snake blocks the foot, and try to wall off the approach after loading. They check exits, cave access, the farmer, harvesting, freezing, resumption, depletion and the original ground. Continue in the player matched 1,383 surveyed rows at the high pool. A save from before this change kept all 2,164 surveyed rows in Fallow and 1,909 in the river zone on revisit, including generated IDs. The final code also guards a farm probe beyond the east edge. The two filmed maps do not reach that boundary.

## Desktop measurements

On the matched four-step walk the earlier and new versions checked 2,000 cells per movement, averaged 368 and 369 writes and 3.66 and 3.36 ms per paint, with four fog uploads each. Inventory return took one paint and zero fog uploads on both. Two 145-frame idle samples per version had zero paints or fog uploads. Filling the waterskin cost one paint, 1,104 writes and no fog upload. The first river paint rose from 5,893 writes and 15.99 ms to 5,952 and 22.91 ms. Fallow rose from 6,757 and 5.70 ms to 6,889 and 8.71 ms. These measurements cover separate paints. Total generation time and longer-term performance remain unmeasured. Profile the full arrival again. No prolonged memory test.

The isolated EditMode runs passed 38 of 38 ground checks, 123 of 123 regression checks and 65 of 65 final checks after the boundary guard. Together they cover 125 distinct cases.
