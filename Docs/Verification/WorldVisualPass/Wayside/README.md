# Wayside · Pilgrimage Rim

[Five-biome opening inventory](AddressReview.md) · [Address review](../../../WORLD-VISUAL-PASS.md#address-review-after-the-overwrit) · [Previous ground pass](../Lastlight/README.md)

## Where the road turns

The Spread road stays level in the two easternmost columns. The fieldstone banks follow the last regrowth on its inner side. At (4,12) both seats, the unlettered stone and the space between them stay on low ground. The benches retain their original behavior. The ascent and harvesting happen north of the gathering. The empty middle, the Blank and the Unsaying have no new construction.

The left and right images use the same world seed, normal zoom, camera and game clock. Each is a crop from the private desktop player at 1,440 × 900. All five already had Lastlight ground art. The player started at tick 19,200 on seed 65. The clock, overland arrivals and camera positions at (69,12) were controlled. Test movement and inventory actions used the player controls.

| Address | Time in ticks | Walk | Top cells | Stair feet | Upper beds |
|---|---:|---|---:|---|---|
| (3,10) | 39,760 | Northern bend | 66 | (72,1) and (76,14) | (74,4) and (75,6) |
| (4,11) | 39,820 | Southern crossing | 42 | (71,18) and (78,18) | (74,18) and (75,20) |
| (4,12) | 39,880 | Above the gathering | 36 | (71,3) and (76,7) | (72,2) and (72,4) |
| (3,13) | 39,940 | Two shoulders | 60 | (71,4) and (74,15) | (73,9) and (74,11) |
| (3,14) | 39,990 | Binderroot bend | 36 | (71,20) and (78,19) | (74,19) and (75,21) |

### The northern bend

![Flat verge and long return](turn.png)

### The low crossing

![Upper passage from the quiet side to the road](slope.png)

### Above the gathering

![The unchanged gathering beneath the Margincress](gather.png)

### Two shoulders

![Regrowth on two shoulders of a single walk](edge.png)

### Binderroot bend

![Binderroot stays on both sides of a low road](roots.png)

## Fit after population

On new visits only, the generator looks for the actual wild crop pair and its original ground, moisture and patch record. It tries shorter outlines when a flight would be buried, a seat obstructed or a low route severed. Both plants must fit on one connected top or both stay on the ground. Where there is no suitable patch to lift, two open beds can take carried seed. A failed fit leaves the original terrain. No extra wild plants, fictional road or free supply appear.

A distinct foundation marker restores the Pilgrimage Rim on Continue. Existing Green Rim and Dry Rim markers still require their own regions. The upper surface uses existing controls, crop and wet soil frames with new heath, stone courses and steps. The material is drawn once when building the current zone's atlas. The raised floor occupies the same one-block height as the earlier banks.

The first live version put three approaches near the northern boundary. On the second pass I moved the planting ground at (4,11) toward the southern fork, drew the (3,13) beds deeper into the bend, and trimmed single-cell projections where an approach cuts through a row. A short rounded return remains by the gathering. This comparison shows (4,11) in the first version on the left and the revised version on the right.

![Revising the crossing at the southern fork](cut.png)

## What happened on foot

[Watch the 38-second walk](Wayside.mp4). The film crops the desktop view, holds some menu frames and cuts travel, loading, repeated strikes and parts of the return. Poses and gameplay come from the foreground player. The final night scene uses a controlled clock and a staged start near the snake.

1. At (3,14) walked east from (69,12). Harvested the ripe Binderroot at (72,11), took the seed and left the knot behind. The younger wild plant stayed at (73,15). Walked around to the west stair and planted on (74,19). Stepped east and watered it. Saved on the terrace at tick 40,230. Continue restored 2,038 matching records and the watering action showed 11 measures left. Descended to (79,19), then reversed the crossing and left via the west side.

![Open soil, a new shoot and a watered bed](Plant.png)

2. Returned to (4,12) at a staged start on (70,3). Climbed the west flight. Harvested Margincress at (72,2). Two ribbons and a seed remained on the high walk, beside the intact younger plant. Descended the recessed front steps to the benches.

![Margincress above the gathering before and after harvest](Margincress.png)

![Across the lip, down the flight and onto the low approach](Steps.png)

3. From (76,13), used Break on the marker to the south. After 21 strikes it became rubble. Both benches retained 12 HP. Saved at tick 40,750. Continue matched 2,033 records. Walked north, climbed the front stair again and exited west. Returned to (4,11) at (70,18) and crossed to (79,18). Advanced the clock to 45,700 and crossed back at night. From a controlled low start at (36,11), stepped north twice. Took damage and bleeding, fought with the dagger and defeated the sari-snake. The combat took place on flat ground.

## Runtime comparison

Compared the original and revised walks on the same seed and clock before the rubble polish. The five matched views had 10,149 survey records with no differences in identity or simulation fields after separating the visible top sprite. The entries below show flat / raised readings.

| Event | Writes per pass | Render ms | Fog cells | Uploads |
|---|---|---|---|---|
| Turn arrival | 6102 / 6228 | 3.81 / 9.10 | 2000 / 2000 | 1 / 1 |
| Three steps north | 32 / 31 | 1.93 / 2.31 | 0 / 0 | 0 / 0 |
| Inventory return | 6102 / 6038 | 3.00 / 3.08 | 0 / 0 | 0 / 0 |
| Slope arrival | 6118 / 6203 | 3.53 / 4.86 | 2000 / 2000 | 1 / 1 |
| Gathering arrival | 6122 / 6190 | 3.89 / 4.85 | 2000 / 2000 | 1 / 1 |
| East shoulder arrival | 6098 / 6214 | 3.43 / 4.24 | 2000 / 2000 | 1 / 1 |
| Binderroot arrival | 6146 / 6219 | 3.55 / 4.22 | 2000 / 2000 | 1 / 1 |

The earlier and revised players recorded zero idle map passes and zero fog uploads over 803 and 792 frames. Each moving step still checked 2,000 cells. The walk to the high Binderroot bed averaged 56 writes per step. The harvest took 31 writes, watering 29. The first hit on the stone refreshed 9 cells, wrote 7 and uploaded no fog. The inventory return still redrew the view. All five arrivals cost more in this sample, particularly the first one. Timing can vary between processes. No speedup or long-session memory improvement is claimed. The earlier ComputeBuffer disposal warning on exit persists.

## Scope of verification

The original build fitted 0 of 35 Pilgrimage walks. After revision the isolated clone fitted 35 of 35 on seeds 1, 17, 64, 65, 777, 1729 and 729490642. There were 1,666 accessible upper cells, 30 to 66 per site. All four ground edges and 14 cave descents remained reachable. In twelve cases both wild plants rose with their original soil. At (3,14) on seed 65 they straddled the reserved road, so they stayed below. The other 22 locations had no wild crop pair. Every location had two growing beds above. Each of the five seed-65 addresses also had a blocked-flight test with a live snake and placement checks against a permanent wall.

All five addresses have normal-zoom comparisons. The foreground walks covered (3,14), (4,12) and (4,11). Movement at (3,10) and (3,13) was tested in the automated suite. Alternate seeds were checked by generation and movement tests. The [377-address inventory](AddressReview.md) covers a separate set of fresh worlds. A selected formation and clear stair endpoints do not establish an address's visual quality, safety or purpose.

## A broken marker

The first walk exposed a problem left over from Lastlight. Stone debris was hard to distinguish from a fleck of turf. The visible rubble owner now uses the existing broken-stone frame. No extra tile sheets or scans. In the first debris test I assumed the renderer would classify the cell as rubble. It reported Unknown despite selecting the real owner. The corrected check follows the actual visible object, hides the stone frame in fog and clears it on removal.

![Intact marker, damage during the walk and final rubble](Marker.png)

At tick 40,750 both loads of the broken-marker save matched the original 2,033 records. The enlarged comparison shows the same scene before and after the tile change. Walked from the changed stone up the front stairs and out west again. The earlier film and layout comparisons predate only the debris polish.

![Broken stone before and after, at three times desktop scale](Rubble.png)

The broad run passed all 450 EditMode tests. After the rubble change 131 focused tests passed, including one new case. That gives 451 distinct passing tests across the two runs. The other 320 were not repeated after the debris change. The separate inventory ran five region checks over the 377 addresses. All game and test runs used the isolated project and private player. No test driver, saved world or study scripts ship in the release.

Repeating the same 16-step walk from the saved marker checked 2,000 cells and averaged 814 writes per step in both builds. These first steps after loading cost substantially more than the walk to the marker. Average render times were 3.84 and 3.35 ms. The capture cadence differed. Neither run uploaded fog on the walk, and the final idle check recorded no passes over 248 frames.

## Earlier visits

Loaded the pre-Wayside world at tick 39,990 in the final player. The already visited locations stayed flat. The saved view at (3,14) matched all 2,037 records. Controlled revisits matched 2,031 at (4,12) and 2,026 at (3,10). The images below show the northern turn, the gathering and the low Binderroot patch in that order.

![Three previously flat visits retained by Continue](Legacy.png)
