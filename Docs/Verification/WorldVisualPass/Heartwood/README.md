# Heartwood · Stump slopes

The western and eastern Grainfields and Buttress Ridge had the older flat stone, even though the earlier regional pass had given individual objects a native sprite. These pictures come from the isolated desktop game at normal zoom. The player started from a copy of the same private world 65 save. The clock, zone arrivals and walk starts were controlled. Mining, movement, fights and saving use the game controls.

## Ground before height

The upper image in each pair is the original player. The lower is the art pass on the same flat map. Each panel crops the 1056 × 600 world view from the 1440 × 900 window. The visible rows matched exactly including entity IDs, blueprints, locations, liquids, coatings and visible owners.

![Western grain at tick 39660, 2370 matching records](West.png)

![Buttress Ridge at tick 39700, 2108 matching records](Cut.png)

![Eastern grain at tick 39760, 2318 matching records](East.png)

The fossil grain follows each formation. Tree crowns, brush and the pale seams sit on the stone. The wild crops no longer draw on black squares. The first mineral pass lost its highlights as successive rows painted over them. The second keeps the facets, gives the descent a visible flight and draws the brine in its existing shallow basin. The integrated build also fills the small black corners around an isolated pool with the surrounding stone.

## Raised workings

The layout is decided on first creation in the ordinary Stump composition plan. It weighs actual ridge overlap and leaves a low mining face near the open crossing. It reserves a dry border, stops short of the four approach paths and keeps each stair on the ground side of its working. The generated layout and local population can change on a fresh visit. No saved site gets a new platform retroactively.

![Western Grainfield with two working ridges](Grain.png)

![The turn in the eastern Grainfield](Turn.png)

![The narrower buttresses and the route between them](Roots.png)

## On foot

[Watch the two climbs, harvest and Continue](Heartwood.mp4). Cropped desktop gameplay at 24 fps with short holds. The first two pictures show the ground pass alone. The player then climbs in eastern Grainfield, mines once and steps onto the emptied seam. After Continue the front stair leads back down. The final climb is in Buttress Ridge.

![Approaching the eastern seam](Seam.png)
![Heavy loose stone left on the worked tile](Stone.png)
![Down the front stair after Continue](Return.png)
![Separate climbs at the toes of the buttresses](Both.png)

All six rises were entered by the player in the isolated world. The start of each walk was staged on ordinary ground, then the player used normal movement. No character was placed on an upper cell. The coordinates below are local ground tiles, with east increasing X and south increasing Y.

| Seed 65 | From | To | Observed |
|---|---|---|---|
| Grainfield (4,2) | 34,4 | 47,6 | Went through the side stair, mined (42,4) and saved on that spot at tick 39860. No room in the pack. One stone stayed up there. All 2,238 visible records matched after Continue. Walked south to (47,7). |
| Grainfield (4,2) | 7,4 | 25,5 | Walked around all four solid veins, down the opposite stair. |
| Buttress Ridge (4,5) | 54,11 | 52,2 | Climbed from the toe twice. Walked north past the vertical seam and out to the left. The first climb triggered a level-up. The video uses the next climb. |
| Buttress Ridge (4,5) | 73,2 | 70,13 | Entered from the right. Walked south to the lower crossing. |
| Grainfield (2,2) | 15,5 | 26,7 | Climbed from the west, turned south beyond the seam. |
| Grainfield (2,2) | 39,6 | 61,6 | Entered from the west. A guardian reached the east stair. Confirmed each end separately on the retry. |

A living occupant can contest a route. At (60,6) an ancient guardian met the player on the stair. Moving back four cells drew it off the landing. A sky-sari killed the test character during the fight. The private state reporter lost its player reference on death. After reloading the private copy, the same east entry worked in both directions at ticks 39940–39960 and the west entry at 39960–39980. The guardian was still alive. No forced removal.

![Guardian at the east end](Blocked.png)
![Guardian follows the player off the stair](Moved.png)
![Walking up from the east on the retry](Clear.png)

## Checks and cost

- The original three slope support checks failed on the old renderer. 156 checks passed in woodribStone. The twelve new playability cases failed on the graphics-only version, as expected. Nine failures on the first integrated layout exposed roots that were too long for the dry lanes.
- woodribSpurs passed all 358 cases including generation, regional rendering, reversible movement, edits, population, harvest rollback, inventory overflow and save/load. Across 21 addresses and seeds (1, 17, 64, 65, 777, 1729 and 729490642), each map had two separate workings, 85–137 upper cells combined, two dry stairs per working and four more veins on the ground. All 11 descents stayed reachable. The tests flood from the west with stairs disabled, then use reversible movement on both levels, checking all open tiles and same-floor working positions. Player movement and a blocking snake exercise each of the twelve stairs in seed 65. A failed fit retains a flat map.
- Each column below lists original, ground-only and integrated player runs. Same arrival, input sequence and clock. Fresh population, combat, visibility and timing vary. Initial art and fog setup costs more than subsequent steps. Inventory return still does a broad refresh. Treat these short samples as observations.

| Event | Writes per pass | Render ms | Fog cells | Fog uploads |
|---|---|---|---|---|
| Western Grainfield arrival | 7482 / 7482 / 7410 | 37.61 / 5.46 / 9.89 | 0 / 2000 / 2000 | 0 / 1 / 1 |
| Three east presses | 7481 / 388 / 308 | 36.65 / 2.38 / 2.48 | 0 / 0 / 0 | 0 / 0 / 0 |
| Inventory return | 7482 / 7482 / 7106 | 36.66 / 4.17 / 4.18 | 0 / 0 / 0 | 0 / 0 / 0 |
| Buttress Ridge arrival | 6550 / 6550 / 6872 | 31.37 / 4.91 / 9.06 | 0 / 2000 / 2000 | 0 / 1 / 1 |
| Three west presses | 4597 / 194 / 145 | 21.50 / 2.10 / 2.13 | 0 / 60 / 0 | 0 / 1 / 0 |
| Eastern Grainfield arrival | 7273 / 7273 / 7227 | 35.55 / 4.30 / 5.30 | 0 / 2000 / 2000 | 0 / 1 / 1 |

The three matched idle groups covered 726, 730 and 705 Unity frames with zero map passes and zero fog uploads. The eight-step climb averaged 285 writes and 2.33 ms per pass. The harvest wrote 242 in one pass, with no fog upload. Walking still checks 2,000 cells per pass. The player logs show the existing ComputeBuffer warning at exit. No exhaustive memory or long-session test. The connected brine patch in the new eastern field still reads as a dark green rectangle at its bends. The single pool has a shallow outline on the restored map. Follow up the connected patch separately.

## Older visit

Loaded the pre-change flat (4,5) save at tick 39700. All 2,108 visible rows matched, including cave position, supplies and living occupants. The new rendering is active and the floor stayed flat.

![Restored old Buttress Ridge, including the original pool and cave](Flat.png)
