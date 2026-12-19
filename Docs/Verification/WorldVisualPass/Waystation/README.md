# Waystation • Caravan Road, December 19

[Watch both courts in play](Waystation.mp4)

At a water stop the columns, red sail and short flight mark a place to rest. A visitor can drink from a single waterskin, then take the empty one to the ground supply. Its first drink is a separate traveler's ration. No water is deducted from the well when the court appears. On a road without a working source, a long freight court links two side entrances. A blue-green sail shades the western end and a basket with a knotflax bandage sits on the loading mat to the east. Both layouts leave the common lane open. The cloth grants protection from the sun and diving attacks, without granting guest rights.

## Matched daylight arrivals

Each pair shows the previous build above Waystation at desktop map zoom. Both used the same isolated seed 65 save. The addresses, order, camera and clock were staged in the foreground player. Weather was left alone.

**(19,13) at tick 39,660.** The short flight comes up from the road side. A separate cut turns toward the existing cistern and its note.

![Cistern at the bend before and after](post.png)

**(14,14) at 39,700.** A crowded stop deliberately left at ground height. A shorter version also failed the fit checks. The existing cistern, its mouth, saltbriar and the ruin stay in place.

![The crowded bend stays flat](lane.png)

**(2,15) at 39,740.** The freight court sits behind the passing bay, clear of the road and exposed trail. The previous visit remains flat when loaded.

![Storage and a second route past the passing bay](camp.png)

**(13,15) at 39,800 and (16,16) at 39,840.** Additional controlled arrivals. The first has a well off to the right. The second stop lies well to the west, beyond the center of the arrival view.

![Eastern approach](trade.png)

![Western approach](shade.png)

## On foot

The 42-second video uses crops of actual foreground frames, sampled at 24 fps with pauses for captions. The water-stop footage switches to a separate night walk and a daylight retry. The freight footage returns to the top with Continue. All movement and interactions after staged arrivals used normal play. The player drank a healing tonic before the walks. No inventory or health edits were used.

### At the cistern

![Arrival, side-by-side with the previous build in a vertical pair](compare.png)

At (19,13) a sky-sari killed the player on the first detour. After reloading, one diagonal and five north steps from (40,12) reached the red sail at (41,6) by the stair at (41,8). A sari-snake followed the player onto the upper stair. The player picked up the skin, struck back, killed the snake with a dagger, reached level 2 and had 30/100 in each of Melee and Short Blades. Look showed dive cover. Drinking emptied the skin. A hound killed the player on the way south after a hit from the bird. Cover does not prevent melee attacks.

![Climb, pursuit, and the upper fight](duel.png)

The Melee and Short blades portion of F3 matched pixel for pixel before and after reloading on the court. These were temporary gains toward the first permanent level.

![Melee and Short blades after the fight and reload](momentum.png)

A second walk from the ground save used a staged night clock of 45,670. The player climbed the same stairs, crossed under the sail, walked down the east stair to (44,6) and reached the old cistern from (46,7). This time the skin stayed on the court. Drawing three units into the empty tonic flask exhausted the cistern. The bird killed the player on the return attempt. Reloading the earlier daylight save restored the original supply. The player took the waterskin, crossed the same stair and filled it from 1/3 to 3/3. The next hit killed the player at the well.

![Night crossing and the cistern](night.png)

![Filling the upper waterskin on the ground and the fatal hit](supply.png)

### On the freight route

![A clear lane with and without the freight court](cargo.png)

At (2,15) a chasing snake bled after the player's counterattack. The player entered from (44,18), saw cover at (46,18), opened the basket at (51,17) from (50,17), and took its one bandage. Walked down the other side at (53,18) and back onto the road at (52,11) with 39 HP. The snake climbed after the player. Continue at (50,17) showed an empty basket and the bandage still in the pack. The player picked up the empty basket, exposing the woven mat, then walked east to the sand at (54,18) again with 39 HP.

![Entering, reaching the basket and going down the other side](crossing.png)

![Loaded basket, empty basket, and the bare loading mat](take.png)

## Generation and checks

The first version hid part of a cairn behind the high lip and put the waterskin over a column. The final version excludes occupied rear margins, leaves the posts visible and uses a stepped loading end. The fit check now reserves the rear margin. The focused run placed 44 courts and the final wider run placed 43 on the same five seeds. Placement depends on the populated cells. The reason for that variation between runs is unconfirmed. The table reports the wider run, where four water courts use a shallower footprint. Both designs keep the full paved road, camp remnants, stair approaches, signposts, wells and ordinary exits. No new trail is painted. The pitched cloth reuses the existing shade and destruction rules. The player can lose the shelter without losing a stair.

| Fixed seed | Raised / ordinary | Water | Freight | North–south road | Cave entrances on raised sites |
|---|---:|---:|---:|---:|---:|
| 1 | 7 / 11 | 4 | 3 | 2 | 2 |
| 17 | 9 / 12 | 6 | 3 | 1 | 6 |
| 64 | 8 / 12 | 5 | 3 | 1 | 4 |
| 65 | 9 / 12 | 6 | 3 | 0 | 3 |
| 777 | 10 / 12 | 6 | 4 | 1 | 4 |
| Total | 43 / 59 | 27 | 16 | 5 | 19 |

All 981 targeted EditMode checks passed in the final isolated run, including Caravan Road, shade, hydration, protected sites and Combat Momentum. On populated sites the tests check the ground routes and every upper cell using movement destinations in both directions. They repeat after removing stock, destroying the sail and revisiting. Additional tests cover traffic blocking one stair, protected foundations and approaches, concealment of the canopy in Look, water consumption, upper glare, damaged cloth, missing cloth, the packed goods and named sites. Only ordinary roads are eligible. The five foreground samples were east–west roads. North–south roads were exercised in tests.

| Isolated load | Matched visible rows | Differences |
|---|---:|---:|
| Old flat (2,15) | 2,059 | 0 |
| New (2,15) on arrival | 2,061 | 0 |
| After taking the bandage | 2,061 | 0 |
| (19,13) after drinking the tonic | 1,983 | 0 |
| On top after the water court fight | 1,708 | 0 |

These counts compare the visible survey rows on load. They exclude hidden cells. The freight pack, empty basket, F3 panel and both returns were checked separately. Three steps east from the old flat save reproduced the flat view with one wandering scorpion at (14,2) instead of (16,1). The image difference was confined to the two scorpion positions. No player saves were opened.

## Rendering cost

| Matched sample | Previous writes | New writes | Previous ms | New ms |
|---|---:|---:|---:|---:|
| (19,13) arrival | 6,093 | 6,135 | 52.54 | 46.31 |
| (14,14) arrival | 6,296 | 6,296 | 12.05 | 11.81 |
| (2,15) arrival | 6,350 | 6,410 | 11.89 | 11.92 |
| Three steps east, per paint | 232 | 233 | 9.98 | 9.47 |
| (13,15) arrival | 6,493 | 6,535 | 12.55 | 12.76 |
| (16,16) arrival | 5,573 | 5,573 | 10.63 | 11.03 |

Visible courts add writes on arrival. The eastward walk still checked 2,000 cells each step with 91 fog cells across three uploads in both runs. The original flat visit in the new build wrote 232 per step. Taking just the bandage took 69 checks, 64 writes and 1.58 ms. Carrying the entire basket took 2,000 checks, 213 writes and 11.24 ms. Neither action uploaded fog. The measured idle intervals recorded no map paints or fog uploads. These timings are short samples with moving actors. They do not establish a speedup.

The material sheet caches paving, cloth states and the full and empty vessels. Losing the cloth invalidates its nine cells. Sky lighting, fog and some weather are still shared across heights. The existing ComputeBuffer disposal warning remains on quit. No extended memory soak was performed.
