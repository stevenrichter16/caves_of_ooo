# Which sari-snake is selected?

A wounded traveler has two healing tonics and two nearby sari-snakes in view at Morrowfast. One snake is injured. The other is soaked. Is it possible to check which one is selected, switch to the ground beside it and cancel without losing a turn?

## Before

Look and Examine already distinguished the two. While choosing where to throw a healing tonic, the cursor moved to the correct square but the sidebar described **you**, including your bleeding and 18/44 HP. The renderer discarded the targeting preview before each paint. Keeping the old Look panel would also have been wrong. Another object on the same square could own that description.

## What changed

The cursor keeps a separate preview for the current throw. Focus identifies the selected body by direction and shows its health and up to two current conditions, with a count for any more. It distinguishes the selected square from the first visible contact. Switching to ground aim drops the creature's health and status. Losing the current target, changing zones or hiding the target invalidates the old preview. Unseen ground can still be selected without reading its occupants. No change to targeting rules, item cost, turns, or the save format.

![Before. The selected snake was southeast but Focus described the bleeding traveler.](1-aim-wet.png)
![South. The injured sari-snake had 4 of 14 HP.](2-south.png)
![Southeast. This sari-snake was soaked and had 14 of 14 HP.](3-southeast.png)
![Same square, ground aim. First visible contact was the snake to the south.](4-ground.png)
![The other saved encounter. Soaked followed the southern creature.](5-south.png)

## Play comparison

The runs used private GameBootstrap Mac players and ordinary keyboard input. The starting point was the [saved Morrowfast encounter](../DrenchDirection20261215/README.md) after using one water, without adding gear, moving enemies or supplying effects. The traveler stood at (59,9) at tick 3610. A gladroot seed did not offer Throw. Both trials used the carried pair of healing tonics instead.

The comparison changes the selected body, then changes aim type without moving the cursor. The practical test is whether someone who checked with Look can recognize the same creature when aiming without leaving the action or guessing from coordinates. A readout that follows the first object on the tile, shows a hidden target or implies ground aim bypasses the nearer snake fails that test.

| Selection | South at (59,10) | Southeast at (60,10) | Traveler |
| --- | --- | --- | --- |
| Southeast was drenched | 4/14 HP | 14/14 HP, Soaked | 18/44 HP |
| Same branch after Continue | 4/14 HP | 14/14 HP, Soaked | 18/44 HP |
| South was drenched | 4/14 HP, Soaked | 14/14 HP | 16/44 HP |

The traveler’s health differed before entering the two branches. The result followed the live creature in each branch. With the cursor still southeast, Tab switched to ground aim, removed the creature condition and predicted the southern snake as first contact. The other useful control was the unexplored tile at (65,13). The closer visible snake at (60,10) was still a known contact. Nothing identified an occupant at the unseen endpoint. A path with no known contact before fog was checked in native tests only.

Escape returned to the original two-tonic stack on the item menu. Exiting the pack and saving kept the same turn, position, traveler HP, snake identities and wetness, pack identities and counts, and 11 water. The fresh Continue repeated the same distinction. No throw was confirmed, so the images establish selection and cancellation rather than an impact result.

## Checks and limits

Six new checks failed against the original behavior while 15 existing focus checks passed. Independent review also caught a redundant sidebar redraw and a clipped second color key. A new idle test checks for unnecessary invalidation. The last-line check failed on the duplicate legend before the shorter control hint. The full color key remains on the aiming overlay.

The camera captures show the world and sidebar at 640 × 480. They omit separate overlays. The keyboard drove the private Mac player. Controller bindings, lost prepared targets, hidden owners, changes from Soaked to Damp, unchanged frames and an unseen path were covered in native tests. No physical controller, Deck, Intel Mac, full regression or frame-time benchmark was run. The public Mac release is unchanged.

All 289 focused EditMode cases passed. On Apple M5, Unity 6000.3.4f1 reported 18.73 seconds for the isolated player build, 4 warnings and zero errors. A separate copy of the existing traveler continued and resaved at tick 24337 with 11/43 HP, 705 drams, the same zone and cell, 32 inventory entries and all three effects on item 2075. The four production files matched their starting hashes.

The practical lesson is to show the intended creature and first known contact independently. The two differ even when the cursor stays on one square. Keep the order of the action and status cues clear before adding more controls. Local evidence is in `~/coo-verification/runs/CombatTarget20261215`, including `old.log`, `red.xml`, `legend-red.xml`, `release.xml`, `publish-play.log` and `publish-target-save-compatibility.json`.
