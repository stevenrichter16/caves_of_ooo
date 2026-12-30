# The bill and the lower lip

[Native source loop](Selected.apng) · [Three performances](Comparison.apng) · [Eight directions](Directions.apng) · [Original player captures](Control.png)

These are **source studies** for W14 and W15. The original player crops show the world before adding an attack drawing. The comparison loops place new poses beside the traveler for an informed self-review. The profile shapes, field patches and estimated one-pixel interaction rim are separate layers. Only the game can establish the final overlap under weather and recoil. User approval remains open.

## Read at native size

[Unlabeled strips](Native.png) · [Shape, gray and color](Value.png) · [First contact on both sides](Contact.png) · [Directions](Compass.png) · [Four stages](Passes.png)

The strips and loops run in order from Magpie through common, marsh and night Reedfrog. Each group of three shows takes 0, 1 and 2. Each strip begins at rest. The columns of the comparison loops show a west hit, east hit, west miss and east miss. The compass pairs a hit with a short miss under it, starting west and proceeding through northwest, north, northeast, east, southeast, south and southwest. The original crops use the two observed maps at 1280×800, world seed 65, tick 3610 and roll seed 2. The three samples are 17, 18 and 23.

| Subject | First reading | Alternatives and decision |
| --- | --- | --- |
| [W14](Bird-4x.png) | The amber bill should go first, well above the toes. The split green train tips against the movement. | **0** holds both toe roots and shows the bill on a low horizontal line. **1** pulls up a wing and releases the rear foot. The raised fan competes with the train. **2** scoops upward. It compresses the chin into the breast and looks like a call on withdrawal. Prefer **0**. |
| [W15](Reed-4x.png) | Two raised eyes, a dark open hinge and a bright lower lip should survive in the same silhouette. | **0** pushes through the forefoot and shuts the mouth. **1** shows more of the frontal cheeks but its short opening resembles the field gulp. **2** springs off the bank with both wrists tucked and a broad trailing web. That last leg still suggests a tail. Prefer **0** on every skin. |

The first pass moved the Magpie's cheek back from the leading edge and separated its ankle on descent. The second kept a light horn pixel at the root and carried the bill out through release. The last tucked the trailing toes for the diagonal dive, pitched short contacts into the right quadrant and drew a separate return. In the west and east High Fields crops at Overworld.11.3.0 (24,14), the first drawing had 9 and 3 pixels inside the traced edge of the moving traveler. The new tip has 8 and 4, with 5 and 6 during pressure.

The first Reedfrog jaw buried 20 pixels in the pack and 21 during closure at Overworld.16.8.0. The frog starts at (34,6) with the traveler at (33,6) or (35,6). Recessing both eyes and opening the hinge reduced those counts to 10 and 10, but the lip missed the smaller Opening Hurt profile. Extending the lower jaw one pixel ahead of the upper restored contact. The new cheek closes at 9 pixels on the pack side. The last pass reinforced the folded shank and staged the angled returns. The front-side body still has 3 pixels of contact on both poses. A later runtime capture should check the packing strap and a cool rain frame. The low diagonal has the greatest risk of resembling a long snout.

## Check what touched the hood

[Original and retest at 1×](WorkingEnd.png) · [Detail](WorkingEnd-3.png) · [South return](Adjacent-5.png) · [Bill colors and overlap](WorkingEnd.csv)

The first row is sample 18 from the original High Fields player, in the same compass order. The next rows are source projections of the first proposal, this revision, first return and pull clear. These hold the traveler's sample-18 silhouette in place so the landing can be read independently of recoil. The traveler mask uses the largest connected region darker or less green than the field within the traveler's cell. The threshold was green below 47 or red greater than green minus 28, with 8-bit channels. The comparison is an estimate when grass and clothing touch. The working edge counts amber, cream and tan pixels in the bill stamp, excluding the eye.

On the first southern peck the feet overlapped the nominal Hurt mask while the bill missed the actual moving hood. The hood in the control started at row 32 of the attacker's frame. The tip reached (24,33), outside its right edge. Tucking the feet and pointing the bill through the center put the new contact at (16,32), (17,32) and (16,33). Seven light bill pixels remain exposed. Both toes now clear the stationary masks too.

On the northwestern peck all six original horn pixels disappeared behind the boot. Moving the eye back and carrying the amber ridge to the skull preserved the tip and exposed three horn pixels. The northeastern view went from two to six exposed. Only bird cels 8, 10 and 18 changed across the three takes. All frog pixels, the other 17 bird drawings and the original residents remain intact. Check this in a running player with a second traveler posture before accepting the trial.

## Timing and projection

The loops hold the original pose for 500 ms between attacks. At the existing combat result, the five drawing exposures are 60, 46, 54, 62 and 78 ms. No attack windup or damage delay is implied. Every APNG was decoded again to verify duration and frame pixels. These are nominal exposure times. No player performance measurements are implied.

| Attack direction | Hit cels | Miss cels |
| --- | --- | --- |
| West or east | 0, 1, 2, 3, 4 | 5, 6, 13, 3, 4 |
| North | 7, 9, 2, 3, 4 | 14, 15, 13, 3, 4 |
| Northwest or northeast | 10, 9, 2, 3, 4 | 14, 15, 13, 3, 4 |
| South | 8, 18, 2, 3, 4 | 16, 17, 13, 3, 4 |
| Southwest or southeast | 11, 19, 2, 3, 4 | 16, 17, 13, 3, 4 |

The left-facing bird uses frontal cel 12 during the last exposure before returning to the right-facing resident. The frog can return through its frontal 4. Cels 14–19 are shared by the three performances within each skin. The three native rows of alternatives are separate [take 0](Take-0.png), [take 1](Take-1.png) and [take 2](Take-2.png) files, each with four 20-cel strips. Common and local skin colors come directly from the original bodies. Mouth reds come from the Reedfrog's existing gulp. All cels use binary alpha, omit the translucent regional ground shadow and fit inside the centered 32×32 frame.

[Projection table](Overlap.csv) uses screen pixels increasing right and down. For the bird, vertical cels face right with offsets (+1,−4) at 7 and (0,+4) at 8. For frogs, both face left with offsets (+1,−1) and (+1,+1). Diagonal 10 takes (±3,−3) and 11 takes (±3,+4). High withdrawal 9 takes (0,−3). The other offsets are zero. The test used Peat Works and Opening bodies facing either way, at rest and hurt, and the union of all ten C residents in both orientations at every other neighbor. All 96 opening poses across the takes and directions intersect all eight masks. None of the 864 tested poses touch the unrelated residents. All short approaches clear the projected marker. These checks compare masks. Live draw order, recoil, visibility, wet ownership, natural triggers and frame pacing need separate player evidence.
