# Lastlight • The three living edges of the Overwrit

[Watch the walk and the waymarker](Lastlight.mp4) · [Coverage map](../../../WORLD-VISUAL-PASS.md) · [Height plan](../../../WALKABLE-UPPER-LEVELS.md)

## The edge you came from

All pictures are crops of the foreground Mac player at ordinary desktop zoom. Read the horizontal pairs from top to bottom and the vertical pairs from left to right. The private run fixed the starting position and clock for each comparison. It used the same seed, viewport and weather progression. The character, plants, wildlife and cave mouths belong to the actual visit.

**Green Rim at (0,9).** Moss and small flowering shoots follow the northern grove. The pair of Hollowchime plants and the descent to their left used to sit on black rectangles. Look for the snake between the patches.

![North edge, original above and revised below](Green.png)

**Dry Rim at (1,13).** The Beating meets the south side in sand. Twig tips, Absentmint and a descent interrupt the pale surface. The change of color is level ground.

![South edge, original above and revised below](Dry.png)

**Pilgrimage Rim at (4,12).** The two seats, stone with a red tie and Margincress keep their old positions at the gathering. The worn edge follows the Spread side. No trail was added across the interior.

![Pilgrim gathering, original on the left and revised on the right](Pilgrimage.png)

**Green Rim at (2,9).** The growth turns along the east side here. Greybladder grows close to the transition.

![Eastern edge, original on the left and revised on the right](East.png)

[The Blank at (1,10), before and after](Blank.png) remains on the previous renderer. The silence and faint traces belong there. The other comparisons were Pilgrimage Rim at (3,10) and (4,11), and Dry Rim at (2,14).

## What changed in play

Walked north from a staged start at (75,18) between the benches. At (75,14) used **Break** east on the ordinary 24 HP waymarker. Eighteen strikes left physical rubble. The floor, Margincress and both benches stayed in place. The close view shows 24 HP, 12 HP, 2 HP and the exposed ground with rubble. Damage advances at the first hit and at 75%, 50%, 25% and 10% remaining.

![Four moments at the same stone, enlarged three times](Stone.png)

The light changed on a controlled clock after the save. The rubble is still quite faint against the turf. This remains the standard rubble artwork.

![Daylight and night at the same benches, enlarged twice](Dusk.png)

After Continue at the gathering, returned to Green Rim with a controlled arrival. From a staged start at (36,11) walked north twice. The snake moved beside the player. Attacking east with the dagger dealt six damage and the snake hit back for two. The film cuts between the strikes on the stone. It shows normal movement and the actual combat exchange.

## Verification

- Controlled seed 65 in an isolated copy. The starting save was at tick 19200. The clock advanced to 39660, 39700, 39760, 39820, 39850, 39880, 39910 and 39940 for the eight locations. The view was 1440 × 900 with 16 × 24 pixel cells. Camera placements put the relevant side in view. No generation, collision, inventory or creature rules changed.
- Compared the prior artwork at `9d9efdf75` against the release work on `0561e99d2`. A separate combat presentation commit landed between those captures. The eight surveys matched all 16,224 visible records, including the identities and positions of both descents and the crops.
- Rejected a first pass that repeated conspicuous triangular points. The current contours use three precomputed curves. The floor and fog sample the same joints, independent of any hidden occupants. Only the ordinary inhabited rim is eligible. The Blank, the Unsaying, special locations and saved lair columns retain their earlier presentation.
- All 263 focused EditMode tests passed in the final run. The new tests check every floor choice on all 22 ordinary addresses at seeds 1, 65 and 777. Each has 11 rims and 11 quiet interiors. The sheet tests check opaque floor pixels at both ends of the day, frame selection, collider absence, tile reuse and disposal. Submitted tiles now check the specific relief frames alongside the original native ownership tests.
- Cold Continue on the earlier Dry Rim save at tick 39700 retained all 2,028 visible records. Restarting at tick 40160 after breaking the stone retained all 2,031 visible records, including the same rubble. Both saves were private test copies.

### Cost in the desktop view

Values are prior / current. These are short observations from the same route. Draw cost covers renderer work per map pass, with fog counted separately. The staged camera rows can contain both arrival and repositioning. They are unsuitable for attributing a precise speedup to the artwork.

| Event | Writes per pass | Render ms | Fog cells | Fog uploads |
|---|---|---|---|---|
| Green Rim arrival | 6142 / 6142 | 25.92 / 5.87 | 0 / 2000 | 0 / 1 |
| Three east presses | 6155 / 58 | 25.63 / 2.41 | 0 / 0 | 0 / 0 |
| Inventory return | 6142 / 6142 | 29.62 / 3.64 | 0 / 0 | 0 / 0 |
| Dry Rim arrival | 6110 / 6110 | 25.94 / 4.30 | 0 / 2000 | 0 / 1 |
| Three west presses | 6123 / 50 | 25.03 / 2.57 | 0 / 0 | 0 / 0 |
| Pilgrimage arrival and camera | 6101 / 6064 | 26.87 / 3.53 | 0 / 2000 | 0 / 1 |
| Gathering arrival and camera | 6121 / 6076 | 31.10 / 4.49 | 0 / 2000 | 0 / 1 |
| East green arrival and camera | 6121 / 6076 | 27.21 / 4.99 | 0 / 2000 | 0 / 1 |
| South dry arrival and camera | 6133 / 6084 | 26.98 / 4.35 | 0 / 2000 | 0 / 1 |
| Blank arrival | 6030 / 6030 | 26.91 / 26.41 | 0 / 0 | 0 / 0 |
| Second pilgrimage arrival and camera | 6117 / 6074 | 29.24 / 3.53 | 0 / 2000 | 0 / 1 |

Eleven idle windows in each run covered 1,364 earlier and 1,373 current frames. Neither run painted the map or uploaded fog while idle. Ordinary movement still checks 2,000 cells per step. Actual writes on the two three-step samples fell from 6,155 to 58 and from 6,123 to 50 per pass. The four steps to the stone averaged 37 writes. Five damage transitions and the final destruction each checked nine cells and wrote seven with no fog upload. The other twelve strikes made no map pass. Advancing the clock to night required a new full pass, followed by 113 idle frames with no redraw.

The living rims opt into the shared relief and fog path. On entry a new fog sheet is uploaded. A UI return can still redraw the full scene. The art uses 156 local frames on the shared sheet with a dusk blend and cached tiles. No additional per-cell texture is created. The existing ComputeBuffer warning remains on quit. No long memory soak or full project suite was run.

These are flat, walkable transitions between materials. No upper route has been added to the Overwrit yet.
