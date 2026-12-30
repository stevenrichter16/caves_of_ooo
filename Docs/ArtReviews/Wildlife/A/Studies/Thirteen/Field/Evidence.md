# Field trials · Wildlife A

[Watch the 44-second gameplay study](FieldTrials.mp4) · [Meals](Feeding.png) · [Crop contrast](Crop.png) · [Pursuit](Pursuit.png) · [Damage](Damage.png) · [Reentry](Reentry.png)

**The feeding rules held. The first grazer setup stacked two crop rows in one cell.** Both trials harvested only the intended row. Keep their transfer evidence and exclude them from judgments about normal wheat art. A Magpie drew the hunter away from the meat in the first setup. Four later hunts ended with a meal.

## What to watch

| Film | What changed | Field views |
| --- | --- | --- |
| 00:00 | Clover Tug and Cricket pounce play for 36 poses with the clock fixed. | Forced controls |
| 00:03 | The right row changes from a pale Y to two dark strokes. Both gestures give way to the same graze. | [Ripe](Ripe.png) · [Harvested](Harvested.png) |
| 00:11 | Both first attempts failed the feeding check. The target changed to a Magpie and the origin cell cleared. The recording ends before the move finishes onscreen. | [Bird below the road](Magpie.png) |
| 00:16 | Farther east, the hunter faces left for two bites. The meat leaves its cell on the third turn. | [Before](Bait.png) · [After](Consumed.png) |
| 00:25 | A second successful site, with the jaw enlarged beside the native view. | [Feeding sequence](Feeding.png) |
| 00:28.2 | The traveler interrupts a resident’s Tail for a pillow at pose 16. Right, right, left, left bring the same hunter from (55,4) to (51,8). The old cell clears. | [Fourth move](Chase.png) |
| 00:34 | One point of direct damage interrupted all five forced gestures. All five targeted the player at sample 08, then moved after one to three waits. | [Five reactions](Damage.png) |
| 00:39 | All five returned in the same zone and cell at tick 3610. Each restarted at pose 0, reached pose 4 in four steps and settled after the selector cleared. | [Dim first frame](Shallows.png) |

**Setup error in 01g and 01o.** The [field before staging](Prestage.png) shows tilled soil one cell right of the grazer. The seed 65 terrain inventory lists Grass and CropRow at (29,14). The probe excluded existing harvestable food but missed ordinary stubble, so it placed a RipeCropRow over that CropRow. The renderer’s DryFieldCell check rejects multiple rows. The recorded food sprite was the world glyph fallback. For the retest, move the grazer one cell left to (27,14) so that food at (28,14) and reserve at (25,14) each sit on grass alone. Keep the renderer’s ownership check intact.

**Readability in the stacked case.** The bright row is an easy false target at 1×. In trial 01o the adjacent grass and the ripe Y differ by only 3.15 out of 255 in BT.709 luma. The cut mark differs from the grass by 40.48. The [pixel comparison](Crop.png) locates that one edge at (465,381) and (466,381) from the upper left. The meat reads more clearly, especially when the hunter turns away from the cricket.

## Turn records

All trials began at tick 3610 in Overworld.11.3.0. Times measure from the first wait input sample to the first capture of each paid turn, including recording overhead. [Meal samples](Meals.csv) · [Reentry, damage and pursuit samples](Field.csv)

| Trial | Animal cell | Starting idle | Paid turns in ms | Result |
| --- | --- | --- | --- | --- |
| 01g | 28,14 | Forced · Clover Tug | 30 / 736 | One harvest, reserve intact |
| 01o | 28,14 | Ordinary · Fold for a Nap | 27 / 672 | One harvest, reserve intact |
| 02g | 23,12 | Forced · Cricket pounce | 14 | Target changed to Magpie |
| 02o | 23,12 | Ordinary · Wash behind the ears | 14 | Target changed to Magpie |
| 02a | 36,10 | Forced · Cricket pounce | 35 / 932 / 1846 | Two bites, one removal |
| 02b | 36,10 | Ordinary · Long stretch | 12 / 930 / 1838 | Two bites, one removal |
| 02c | 43,13 | Ordinary · Wash behind the ears | 12 / 930 / 1848 | Two bites, one removal |
| 02d | 43,13 | Forced · Cricket pounce | 12 / 1146 / 2062 | Two bites, one removal |

The grazer returned to rest at +1417 ms in 01g and +1366 ms in 01o. The two successful forced hunts kept the selector active until removal. 02a showed sheet frame 74 at removal and returned to rest 70 ms later. 02d showed sheet frame 74 at removal and returned to rest 21 ms later. The two ordinary hunts were at rest on removal.

02d has a **532 ms gap** before turn two. Both feeding events are recorded, but the interrupted sampling cannot establish whether the hunter returned to rest between them. Its frames appear only in the sheet. The two Magpie attempts produced no feeding events. The forced case still had its selector at the failed assertion. The probe clears it during teardown.

## Method and limits

- **A13 · 79e8bd43e**. Standalone Unity, seed 65, 1280×800, camera scale 1, initial facing south. The five reentry and injury sites use the coordinates on the sheets. The unforced resident in Overworld.12.6.0 started with the player at (49,10).
- The animals and food were staged. Normal rules handled the waits. Forced cases completed a cosmetic loop first. Ordinary cases let the game choose an idle. Each event records interaction with the specific item. A successful harvest required both the fed and harvested flags. Meat required both consumption and removal.
- The damage probe used the game’s damage service directly. Weapon contact, combat balance and save compatibility are outside these checks.
- The silent film opens with 12 Hz controls. Meal motion at 00:06, 00:19 and 00:25 begins 200 ms before input. Each 60 Hz video frame shows the latest sample without interpolation. Still cards compare separate captures. Playback speed cannot establish game performance.
- All 16 meal endpoints and 20 injury samples matched the corresponding full-screen pixels exactly. The encoded movie decoded through all 2,640 frames. Each of its 684 timed frames was checked against the source crops.

This is an informed review of the captured build. Creative approval remains open.
