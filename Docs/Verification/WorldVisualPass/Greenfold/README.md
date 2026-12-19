# Greenfold · The Overwrit’s Green Rim

[Watch the climb, harvest, Continue, planting and return](Greenfold.mp4) · [Address register](../../../WORLD-VISUAL-PASS.md#address-review-after-the-overwrit) · [Ground art](../Lastlight/README.md)

On seed 65 the northern bank bends around a cave, the middle bank offers open soil, and the east bank carries Greybladder between two side stairs. A player can take seed from one bank to another. Every planted bed, loose item and actor uses its actual walking level. The lower walk and all cave descents stay open.

## Desktop comparisons

Same seed, window, camera, zoom and staged clock for each pair. These are crops of live frames from the private desktop player. The video enlarges the action with nearest-neighbor scaling, adds titles, cuts the save and travel waits and holds the menus for reading. The fixed clock, arrivals and starting squares were controlled. Steps, inventory, harvesting, watering and saving used ordinary inputs. No terrain, seed, crop or item was supplied for the demonstration.

**North (0,9)** at tick 39,660. Lastlight above, Greenfold below. The Hollowchime hangs over the front, east of the cave stair. Follow the upper surface from the timber flight on the left to the recessed stair on the right.

![Ground and planted north bank](North.png)

**East (2,9)** at tick 39,850. Lastlight left, Greenfold right. The two plants stay at (72,2) and (72,5). The bank curves away from the open interior and narrows to a second flight.

![East rim before and after](East.png)

## One seed across two banks

1. Started the walk at (70,1) in the east, climbed right, then used **Harvest onto the ground** south from (72,1). A cup and a seed replaced the ripe plant one floor up. The younger plant stayed put. Saved while still above.
2. Loaded the harvest at tick 39,880. All 2,032 visible records matched. Moved onto the bed, took both items, followed the bank and descended east to (79,8). The clip cuts to a controlled arrival at (1,9) carrying that same inventory.

![Climb, harvest, crossing and descent](Crossing.png)

3. Started below the middle bank at (70,9), climbed the front steps and stood on the open bed at (67,4). Selected **Plant here** on the carried Greybladder seed. Stepped west and watered the shoot with one charge from the liquid flask. The flask went from 12 to 11. Saved above at tick 40,130, then walked out by the west stair to (58,3).

![Standing over the bed, new shoot, wet soil](Plant.png)

## How the banks fit

Only fresh Green Rim generation proposes the bank, after the ordinary population and descent placement. No extra generation roll. A ripe crop and its younger neighbor keep their IDs, original soil, moisture history, location and patch receipt. Unassigned sites instead rank bare pairs close to regrowth. They create no free harvest or new wild crop record. A failed layout restores the original ground. The support below a working bed is unusable. The other supports can retain only inert, marked Overwrit terrain during load.

The first seven-seed sweep missed two sites. Seed 1 at (0,9) had a real bed at x=2 beyond the initial margin. The edge can now extend to retain that crop. On 777 at (2,9), a proposed empty bed cut off a ground route. The search now retries another patch of turf with full access checks. Keep the conservative skip if no safe arrangement works on another seed.

The first save trial also caught an occupied-foundation rejection. The loader now recognizes a single, tagged, inert ground owner on this rim. A solid impostor must still fail. Two cold round trips check harvest, planting, water, the absent old plant and both routes. Tests also cover a blocked stair with a second way down, refused permanent walls on landings, denied support removal, a low actor trying to harvest above and crops with no assignment. The crop census follows real steps and distinguishes the two physical cells at the same coordinates.

## Rendering and cost

Greenfold uses connected turf and exposed roots over a pale seam, with cut-in front steps or side flights. An atlas built for the bank holds 37 bed frames. These cover open soil, three stages with wet and dry furrows for the five local species, and a general seedling family for other crops. The bank adds no per-frame animation loop.

Matched Lastlight / Greenfold samples, 1,440 × 900 desktop at ordinary zoom. Times are milliseconds per render pass in a single run. The east sample includes the camera change. The separate gathering and Dry and Pilgrimage visits are controls.

| Event | Writes per pass | Render ms | Fog cells | Uploads |
|---|---|---|---|---|
| North arrival | 6142 / 6286 | 5.87 / 10.36 | 2000 / 2000 | 1 / 1 |
| Three steps east | 58 / 51 | 2.41 / 2.30 | 0 / 0 | 0 / 0 |
| Inventory return | 6142 / 6110 | 3.64 / 3.69 | 0 / 0 | 0 / 0 |
| Dry Rim control | 6110 / 6110 | 4.30 / 4.09 | 2000 / 2000 | 1 / 1 |
| Three steps west | 50 / 51 | 2.57 / 2.25 | 0 / 0 | 0 / 0 |
| Pilgrimage Rim | 6064 / 6064 | 3.53 / 3.57 | 2000 / 2000 | 1 / 1 |
| Gathering | 6076 / 6076 | 4.49 / 3.75 | 2000 / 2000 | 1 / 1 |
| East arrival and camera | 6076 / 6104 | 4.99 / 4.08 | 2000 / 2000 | 1 / 1 |

The five matched arrivals retained 10,152 visible records, comparing IDs and simulation fields separately from the changed top display. No idle map passes or fog uploads over 1,000 baseline and 991 new idle frames. The first north arrival cost more. This sample cannot establish a timing improvement. Each walk step still checks 2,000 cells. The two-step east climb averaged 50 writes per pass, the harvest wrote 18, and watering wrote 21. None of those actions uploaded fog. The existing ComputeBuffer disposal warning appeared on exit. No long memory soak.

Evidence uses the isolated clone4 and archGame player. Private runs are marginGold, leafbankFlat, leafbankRaised and leafbankWake. The filmed seed 65 layouts predate the two fit corrections for seeds 1 and 777. The final sweep checks the same seed 65 addresses and stair coordinates.

## Checks

On seeds 1, 17, 64, 65, 777, 1729 and 729490642 the full 21/21 Green Rim locations passed after population. Nine had wild pairs, twelve had empty beds and nine had a cave descent. Two stairs per bank. On seed 65 the north, middle and east banks cover 74, 59 and 40 cells. The first broad run, leafbankGold, passed 719/720 including all three world crop censuses. Its one failure expected Hollowchime in a ground-only view. The revised rendering test requires an empty lower view and distinct upper soil and crop sprites while retaining the old assertion for flat crops. No production code changed after that run. All 101 tests in leafbankBedCheck passed, including the full affected fixture. Latest result per test across the two runs gives 732 distinct passes.

## Final player and saved world

The release candidate in leafbankNext loaded the watered bed from leafbankGardenSave. All 2,027 visible rows matched and the water action showed 11 charges. Walked west out of the bank. Returned to the north in the same save, with the snake now roaming. From a staged (49,3) start, climbed the side steps, reached (62,6), harvested the Hollowchime onto (62,7) above and descended at (68,5). Walked around to the pre-existing cave stair at (56,7) below. Checked the stair and saved there without entering the cave. Continued on low ground to fight the sari-snake using a dagger, bleed and Rejoinder. A separate, forward-only clock change to 45,700 tested the side stair at night in both directions.

![Hollowchime above, standing on the cave stair, staged night climb](Descent.png)

The old flat world from leafbankEarlierSave reloaded in leafbankEarlierCheck. All 2,026 rows matched at (1,9) and all 2,036 matched on return to (0,9). Both stayed flat. Visiting the untouched east (2,9) in that same world produced the new bank with the two Greybladder plants.
