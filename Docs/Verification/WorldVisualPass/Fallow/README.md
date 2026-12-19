# Fallow • the broken crofts

## Before implementation

The Spread’s harvest customs come from [the history](../../../../Lore/History/03_History.md#L128). The [Fallow brief](../../../DesignLab/BiomeLayouts/CHUNK-TYPES.md) and [field notes](../../../DesignLab/BIOME-LAYOUTS.md) call for broken boundaries and a clear way around them. Harvest and river customs outlast the people who worked here. Keep the old shrine bank open and let the straight cuts give way to thorn. This is original landscape design using the game's existing harvesting, sight and exploration rules. No borrowed encounter.

| Assumption | Checked against the game | Decision |
| --- | --- | --- |
| The two study addresses show a hunt and a work party | Both (8,9) and (7,11) roll WorkGang in seed 65. The second has a shrine, a sign, two crates and a peat bog. | Also record (12,6) and (8,1), actual HuntThroughCover assignments. |
| A hedge already screens an archer | Cell.TallHedge requires a live, destructible woven owner of height 2. The entire 2,000-cell day view was visible on both walks. | Raise only short sections on existing hedge lines. Use the same test for character and player sight. |
| Every tree can take a visual tag | SpreadExplorationHunt takes a final receipt on its tree. It runs at 4001 and the work party at 4300. | Work after the hunt. Keep its entire live cover packet unchanged. Use dry grass for old cultivation marks. |
| The plots are interchangeable | SpreadCompositionPlan.LandscapeObjectAt leaves a work lane every third column. The tree belt can be at either end. | Read the existing tree positions and actual gaps. Leave the paths, supplies and trees in place. |
| Work party landmarks are free to dress after placement | The six-seed check rejected five runs. TryWorkGang also snapshots its chosen post, including its appearance properties. | Finish the hedge first at 4290. Leave the whole walk available for the work party to choose its positions and capture the actual post. Keep the final validators intact. |
| Removing the hedge updates all affected sight | Cutting it left 1,333 cells visible. The old code repainted the nearest 45 cells and uploaded no fog. The failing epoch test confirmed the renderer received no change. | Count membership changes of height-two hedge owners alongside walls. Check height even after the destruction flag is set. |

## Two plans

* **Last gate**. Follow a straight central cart width from the sack. A worn crosscut runs up through a real hedge break into the remains of parallel beds. A short high hedge screens the field side. The outside lane stays open for escape.
* **Thorn island**. Walk around a compact stand instead. Two ways past the trunks rejoin on the other side, with standing stubble bleeding out into open grass. The return leg runs clear of water, stock and the old shrine.

## Two walks in the Spread

These are crops of the foreground Mac game at 1440 × 900. I staged the map arrivals and daylight in the private seed 65 world. Each pair uses the same arrival point, tick, camera and zoom. The upper image is the earlier build. All actors, hazards, stock and trees came from the game.

### Last gate • (8,9)

The player stands where a cart track turns north. The sari-snake can follow through the broken hedge. Try slipping around the high section to break sight, or take the long way past the sack.

![The last gate before and after](last-gate.png)

My first route traced two precise boxes around empty lawns. The old ground was still clear but the bends looked like markings on a plan. I moved the turn toward the existing gate openings and broke the bright lines into patches of dirt and grass. The dark area in the northeast is unseen ground behind the standing hedge.

![First trial and revised track at the same gate](revision.png)

### Thorn island • (7,11)

The return leg now comes down between the broken hedges to a crate. A walker rounding the outer side of the trees has a separate way back. The river shrine and reeds are still in the open to the southeast.

![Two ways past the thorn stand](thorn-island.png)

### Through the gap

The snake followed the player north, caught up near the stubble and died in the fight. The player leveled up and cut the hedge from (43,7), then stepped through the new opening. The loop uses selected frames of that walk at two steps closer than the comparisons. It skips the level announcement and repeated strikes.

![Sari-snake chase and a new exit](chase.gif)

From the same square, the last hit took the end off the tall section. The visible count rose from 1,333 to 1,525 before the next step. The remaining hedge still blocks sight. After Continue all 2,004 visible records matched, including open grass at (43,8).

![The last standing stem and the view after cutting it](opening.png)

The six earlier blows took incremental passes of 15–61 cells without fog uploads. The last blow needed one full visibility pass, 4.60 ms, 248 changed fog cells and one upload. The following idle check did no work. After walking two steps through the gap I saved, then staged later light. The light change triggered one 4.49 ms paint with no fog upload.

![Daylight and a controlled late hour at the gap](dusk.png)

### Returning to the crate

I followed the west side up to the northern hedge. A second snake killed the merchant and pursued the player to (47,3). On the far side a scrabbler reached the path at (58,7). The player used both healing tonics, defeated both pursuers and returned along the south side. The open grass beside the river shrine remained clear. At (39,18) I put two pieces of dried meat in the crate to make room for its dagger. After Continue the dagger stayed in the pack and the meat stayed in the crate. All 2,099 visible records matched.

![Crate with both items, then the stored food after Continue](crate.png)

Opening the crate and attempting to take too much caused no world paint. Returning from the successful transfer checked 40 cells, wrote 24 and took 0.73 ms without uploading fog. Returning from the pack after drinking a tonic cost one full paint at 4.38 ms with no fog upload.

## How new ground works

In the manager's existing generation attempt, attach a croft pass only to current Fallow wilderness with an ordinary, work party or hunt assignment. The three protected opening addresses, Woven Doll, reference glade and authored situations keep their existing builders. The gate and island use the same side-connected search as Flower Meadow. Only the meadow reserves its trail. The crofts leave placement, yield, ownership and walking rights with the original ground.

`new Crofts(zone,p).Arrange(entry.Family==SpreadExplorationFamily.HuntThroughCover)` follows actual tree belts and large patches of reachable turf. Connected marks belong to the grass. The harvest rows are old cuts in grass without harvest actions. In ordinary and work party crofts the standing plants carry their own sprite keys. Existing hedge owners still control sight, collision and destruction. At hunts even the cover tree keeps its original art and sight. The hunter records that exact tree early in generation.

The palette supplies 32 connected tread frames, 24 ground variations, five tree and four shrub silhouettes in daylight and dusk. The ground uses the existing visible floor and the live coating check. A wet tile takes priority. No extra update loop or separate texture was added. The sheet has 65 more logical frames. Footsteps and combat use the existing animation and turn systems.

## Matched desktop costs

The same private save supplied all four cold map arrivals. Measurements are short foreground samples from the Mac player. The baseline is Bellbank code. The revised figures below are from the layout and art pass before correcting stationary hedge destruction. No hedge was removed during the timing walks. Both builds inspected 2,000 cells per movement paint. The two work party screens change visibility as the player walks. The hunt views give a closer comparison at equal load.

| Day sample | Mean ms per paint, before → after | Tile writes per paint | Fog cells changed | Fog uploads |
|---|---:|---:|---:|---:|
| Last gate arrival | 5.05 → 6.27 | 7,110 → 6,766 | 2,000 both | 1 both |
| Four steps east | 2.44 → 2.98 | 293 → 384 | 0 → 304 | 0 → 4 |
| Thorn island arrival | 3.83 → 5.27 | 6,910 → 6,465 | 2,000 both | 1 both |
| Four steps west | 2.21 → 2.75 | 239 → 286 | 0 → 340 | 0 → 4 |
| Hunt (12,6), four east | 2.26 → 2.40 | 264 both | 0 both | 0 both |
| Hunt (8,1), four west | 2.20 → 2.44 | 246 both | 0 both | 0 both |

The first attempt spent 4.14 and 3.80 ms on the two hunt walks. I moved the marker check ahead of extra grass validation and reused the renderer's approval for simple turf. The later samples remained slower than baseline. The idle samples each had zero paints and zero fog uploads. A longer timing and memory run, weather and more light levels remain open. The existing ComputeBuffer disposal warning still appears on exit.

## Ownership and Continue

The hunt trials matched all visible survey records at arrival and after movement, including both hunter and prey positions. At (12,6) the Furrowstalker moved from (55,4) to (51,6) as the grazer reached (48,4). At (8,1) they moved from (14,4) and (10,4) to (10,4) and (7,4). These were controlled arrivals and short walks. I did not follow either hunt to its end. The old (7,11) save's 2,230 visible records matched on Continue. Neither that field nor the already visited (8,9) received a trail on reload.

![The same hunt on arrival and after four steps at (12,6)](hunt.png)

## Six worlds and code review

Seeds 1, 65, 817, 1729, 3391 and 88041 produced 81 eligible crofts. Of those, 61 took the lane and 20 the loop. All 20 loop walks had a cycle in their connected ground. The test checked connected dry tracks, the four map approaches and a reachable neighbor at each of 331 supply, landmark and stair positions. Across the six worlds there were 24 hunt assignments and 43 work party assignments. These are assignments, not a claim that every native population roll produced the encounter. The separate three-seed hunt census committed 17 of 17 compatible pairs.

- **High, corrected.** The first generation order invalidated work party posts. The corrected order leaves actor selection and validation to the existing encounter builder. The hunt path adds no new reservations and leaves cover receipts alone.
- **High, corrected.** A tall hedge could disappear while the ground behind it stayed hidden until movement. The renderer now gets one visibility change even though destruction has already set the hedge's Gone flag. No Wall tag, new material or digging verb was added.
- **Medium, open.** The walking path is still angular in places. Hunt sites retain the older green plant silhouettes. Continue timing full movement refreshes and check the path in actual rain.

## Damage to a standing hedge

Steven asked for damage to follow the cave walls. I checked the actual `WallArt.DamageStage` comparisons and the stationary strike path in `DestructionSystem` first.

| Assumption | Observation | Design |
|---|---|---|
| Every hit already refreshes this kind of cover | Only a wall has the wall callback. Solid plants have one halfway change. The upright hedge looked intact at one HP. | Repaint the hedge when it crosses a wall fraction. Keep the ordinary vegetation rule for other plants. |
| A broken crown means open ground | Even a nearly cut hedge still has a solid body. Tall sections block sight until gone. | Show pale freshly cut wood, snapped branches and a tangled barrier across the gap. Save open ground for destruction. |
| Look can show the adjoining run | The native hedge portrait intentionally uses an isolated shape. | Apply the same damage to an isolated portrait without revealing neighbors. |

The common `DestructiblePart.DamageBand` uses the cave walls’ integer comparisons. A large strike goes straight to its final band. No new state is saved. The same live HP drives the field and its isolated Look portrait. For the standard ten-point hedge the stages are as follows.

| Remaining | HP | What changes |
|---|---|---|
| Full | 10 | Existing unbroken crown |
| Under full and over 75% | 9–8 | First nick exposes light wood |
| At most 75% | 7–6 | Torn fork with leaves on the ground |
| At most 50% | 5–3 | One tuft left on the far bough |
| At most 25% | 2 | Bare fork and loose chips |
| At most 10% | 1 | One splintered post and a fallen cane |
| Gone | 0 | Ground and any newly visible cells |

The palette adds 160 frames for the two heights, five cuts and 16 existing connection shapes. The first attempt ignored the world mask when selecting a cut in Fallow. Three failing hidden-neighbor tests caught that. The revised version uses the shape approved by the world renderer and keeps the isolated mask in Look. The 223 selected tests then passed, including all nine positive damaged HP values in five contexts, destruction, wall fractions, vine walls, terrain joins, Fallow layouts, restoration to full health and hidden neighbors. This set overlaps the earlier 692 tests.

In the first field trial I saved beside (44,8) with the tall hedge at 4 HP. All 1,974 visible survey records matched after Continue. The hedge still had 4 HP. The controlled change of light took one paint and no fog upload. I then made the second cut wider, retained more leaves at half and left only one full upright on the final chip. The material changes are confined to visible native Spread wilderness hedges. I did not change ASCII mode, HP, strike rolls, blocking rules or the look of a healthy hedge.

### Final daytime walk and controlled light

I unequipped the dagger to take smaller bites out of the hedges. The labels in these enlarged crops come from the live HP of each standing hedge. Each strip is a single hedge from a fixed position. The loop shows the tall section, its removal and the step through it. I omitted blows that left the art in the same band.

![Tall hedge at (45,8) from 10 HP to one](stages.png)

![A path through the cut](thorn-cut.gif)

![Low hedge at (39,8), with a shorter cut base](low.png)

![A low hedge at six HP in daylight and controlled late light](late-cut.png)

The last 37 focused checks passed. In the final player, the six nonfatal strikes on (45,8) checked 29–52 cells per turn, took 0.26–0.81 ms and uploaded no fog. Removing that tall section changed 82 fog cells and triggered one full paint and one upload. Removing the low section took 0.62 ms, checked 42 cells and uploaded no fog. Actors still moved on those turns. Staying in one damage band avoids an extra hedge refresh but other activity can still repaint nearby cells.

At (38,8) I saved at 6 HP and verified the same cut after Continue. All 2,176 visible records matched. The late light change took one full paint in 5.37 ms without a fog upload. I repeated both hunt walks on the final art. All four visible surveys matched the baseline. Step times were 2.37 and 2.29 ms for 264 and 246 writes per paint, with no fog uploads. Both remained slightly above the baseline in the short sample.

### Files and remaining checks

Generation uses SpreadFallowBuilder, the shared SpreadFootpaths search, SpreadMeadowBuilder and OverworldZoneManager. Zone records a change of sight on removal. DestructiblePart and DestructionSystem supply the shared bands and refreshes. WallArt, PeatWorksPalette, PeatWorksRelief and EnvironmentSpriteRenderer handle the sprites and Look. SpreadFallowTests and FlatPixelSpreadEnvironmentTests exercise the new layouts and materials. I did not test fire damage in play or inspect every seed in all seasons.
