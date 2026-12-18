# The bell banks of the Spread

[Other Spread layouts](../../../DesignLab/BIOME-LAYOUTS.md) · [Survey map](../../../WORLD-VISUAL-PASS.md)

## Before changing generation

| Question | Observation on seed 65 | Design decision |
|---|---|---|
| Is (7,7) a fresh sample? | The private save has a cached legacy meadow there with 104 conjured flowers. | Leave it alone. Start at (10,9) and compare (9,9). |
| Can a player harvest the bells? | Natural charm-flowers are lasting vegetation. Only the separate conjured flowers have the temporary charm. | Keep every natural flower. Use actual stock for the pickup test. |
| Is there already a route? | At (10,9) the old crescent surrounds a stand of trees. At (9,9) three stripes are cut by walls, a vent and the crossing. | Use the grove for an inner walk. Bring two banks up to the sign and bowl in the other meadow. |
| Can the opening gardens use these shapes? | The tempering shelter and trapper have their own source and placement rules. | Leave their land, stock and presentation alone. |

The persistent bells come from the existing Spread blueprint. [Everyday magic](../../../../Lore/History/09_Magic.md) describes the separate short-lived displays. No new reward or timed spell is assigned to a meadow.

## On foot at the fork • (9,9)

![Original avenue and the new split in the coral flowers](avenues.png)

In both matches the upper view is the old meadow. The bottom view is the same arrival in the new one. These are cropped foreground Mac player captures at 1440 × 900. The map arrivals and daylight were staged. Local steps, hits, bleeding and loot happened through the game controls. I entered (10,9) at tick 39,660, walked three cells east and reached (9,9) at 39,690. The comparisons use the same clock, cameras and coordinates. An earlier draft run with an open interaction menu was discarded.

On the first visit the wall hid 14 of the 339 natural flowers. Counting visible sprites would have given the wrong target. The new pair of banks keeps all 339 and leaves a low crossing around a single flowering tree. The overturned cart, its strongbox, two sacks, the sign and bowl, the farmer's wall, the vent and the shrine all stayed where they were.

I saved four steps west of the arrival. Continue matched all 2,331 visible records and put the sari-snake immediately north of the player. It struck for two damage. Two dagger hits and bleeding killed it. From (38,12) I turned northwest, examined the sign from (30,8), reached the fork at (23,8) and took the southern arm via (30,16). I got back to (38,12) without crossing the tree.

![The flowering tree at the fork, then the same spot after the last strike](tree.png)

The lone tree is an ordinary solid, destructible tree. From (32,11) the last strike cleared the cell above me. It took one incremental paint. No bloom, shadow or collision remained there after Continue. I walked through the opening. All 2,279 visible records from the cut matched, including the other trees.

![The opening at the fork at tick 40,470 and with the clock staged to 46,260](dusk.png)

## Inside the crescent • (10,9)

![The original crescent and a broken bank around the returning footway](crescent.png)

The 191 bells now wrap the grove in a broken arc with smaller sprays inside the bend and near the eastern stop. The outer grass stays open. The path follows the grove and bends west of the actual sack. The stairs at (60,6), berry bush at (4,10), hollow stump at (16,20) and two forage vipers remain.

![Walking from the north bend toward the sack through the mauve bell banks](path.gif)

I came back after cutting the tree in the neighboring meadow. A second sari-snake hit my arm for six damage. Bleeding cost one more HP. The loop starts after the fight and shows the first twelve steps from (40,7). I turned south at the eastern edge and opened the sack from (53,17).

![Dried meat inside the sack and the view after taking it](sack.png)

Taking the dried meat filled the pack from 20 to 22 pounds. I saved at tick 40,800 with 34 HP.

Continue matched 2,206 visible records, kept the meat in the pack and left the sack empty. The southern arm took me to (39,20), then to the western turn at (26,12). I reached (40,7) again on tick 41,370. The full marked circuit took 80 walking turns, with a separate turn for the pickup.

The pre-change save at (9,9) matched all 2,316 visible records on reload. It retained its original 14 trees and 339 flowers. The new version of the same meadow has 15 trees, including the single new tree at the fork. The comparisons check visible surveys, controls and the stated owner counts. They do not compare the full save files.

## What the player can change

The new meadow builder runs after the original land and supplies have been placed and before the forage encounter. It works only on eligible quiet and snake-forage meadows. It fits the trail to connected, unoccupied grass and moves the existing natural bells between legal cells. The lone tree goes in only where it can stand clear of approaches and leave a walkable ring around it. A cached meadow never runs this builder again.

The first playtest showed regular rows of stems and a wide yellow line. The final version varies flower height, darkens the petal folds and lets grass interrupt the worn edges. Twenty-four flower variants share eight animated sprays. Wind changes the art independently of game time. Look reads the same visible plant material. Removing a plant leaves the ground beneath it. The two protected opening gardens keep their old art.

## Short matched Mac samples

| Sample | Original → revised ms per paint | Writes per paint | Fog cells changed | Fog uploads |
|---|---:|---:|---:|---:|
| Arrival at (10,9) | 5.43 → 6.02 | 6,865 → 6,869 | 2,000 both | 1 both |
| Three steps east | 2.15 → 2.83 | 291 → 290 | 24 both | 1 both |
| Arrival at (9,9) | 4.13 → 4.89 | 7,394 → 7,426 | 2,000 both | 1 both |
| Four steps west | 2.57 → 3.13 | 462 → 475 | 161 both | 4 both |

The two 0.9-second idle samples had no paints or fog uploads. The last tree strike checked 56 cells and wrote 24 in 0.89 ms. Opening the sack caused no paint. Taking the meat and closing the menu checked 47 cells and wrote 33 in 0.76 ms. Neither local action uploaded fog. The staged change of light took one full paint at 4.69 ms with no fog upload.

The short movement samples were slower. The foreground release player was also open during the revised comparison. These timings cannot separate its cost from the new art. Movement still checks 2,000 cells per step. A longer memory run and live rain remain open. The existing ComputeBuffer warning still appears on exit.

## Test coverage

All 547 selected Unity Edit Mode tests passed. Seeds 1, 65, 817, 1729, 3391 and 88041 covered 36 crescents and 37 split banks. The tests counted 19,298 natural flowers against the original plans. The four edge crossings stayed connected, and each of 320 sampled supplies, plants, stairs and other landmarks had an adjacent reachable cell. Mobile creatures were treated as movable. The checks also covered protected sites, hidden and removed subjects, underfoot materials, wet grass, the older fields and the exploration pipeline.
