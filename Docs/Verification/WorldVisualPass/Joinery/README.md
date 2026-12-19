# Joinery • One building, independent parts

[Building sprite handoff](../../../BUILDING-SPRITE-HANDOFF.md) · [Watch the 26-second walk and damage sequence](Joinery.mp4) · [Previous summit pass](../Skycup/README.md)

## Read it from the approach

The white cross identifies a first-aid shelter in Summit Scrub. The cut log ends identify a timber store in Rim Forest. The sign sits on the gable. The small bundle belongs to the sill. The wooden crate beside the shelter holds the actual supplies. Both buildings have a walkable opening, a stone windbreak and a sheltered threshold at +1.

**Previous Skycup artwork.** A fixed drawing was divided across tiles. A single canopy protected all nine squares.

![Earlier first-aid shelter and timber store](Previous.png)

**Joinery.** The footprint now selects planks, a sill, posts, roof sections and details independently. The stone windbreak uses three actual wall blocks. The same kit also builds a wider 5 × 4 porch in the tests.

![New first-aid shelter and timber store at the same two locations](Shelters.png)

[Full desktop playfield in the scrub](Scrub.png) · [Full desktop playfield in the forest](RimForest.png)

## Break one part

The three views show the intact shelter, the open left pitch and a missing floor tile to the right of the traveler. Notice the exposed lantern and rear wall. The dark patch of stone on the right still has shade. The stair, platform, supply crate and other roof sections remain usable.

![Intact building, missing panel, then missing floor elsewhere](Blocks.png)

One stationary strike changes the local tile. The roof panel at (47,15) went from 12 HP to 11, 8, 5, 2 and then zero. The strip shows the intact, first hit, half-strength and removed states. The original boards at that address still had 18 HP.

![Roof detail at 12, 9, 5 and zero HP](Wear.png)

At (48,16) the menu offered both parts. The traveler chose the timber floor, broke it over seven turns, and left the 12 HP panel above it intact. To repeat this, use **C**, choose the direction, select **everything here**, then pick the part and **break**. Look for the material under the missing tile and check shade on the square.

![The two targets on the same tile](Parts.png)

## Real play and persistence

All views came from the foreground desktop player in an isolated test profile. Seed 65, 1440 × 900, ordinary game zoom. The full playfield crops remove the sidebar. Close views use nearest-neighbor enlargement. The part picker and old-save comparison were captured before the movement update. The walks, strikes and restart were repeated on the combined build. The recording combines captured walks with held frames of the menus, hits and reload. Arrival, daylight and starting positions by the stairs were staged. Movement, interaction, damage, taking supplies and saving used ordinary controls.

| Place | What the traveler did |
| --- | --- |
| Summit Scrub (3,4) | Arrived at tick 39820. Walked north from the south steps at (47,19) to (47,16). Opened the crate to the west and took a knotflax bandage. Broke the two parts and saved at tick 39980. |
| Fresh process | Continued with both openings intact. All 2,234 surveyed rows matched, including owner identities and health. Walked across the bare tile and out to the east steps at (56,16). |
| Rim Forest (2,3) | Climbed from (32,22), took salvaged timber from the crate to the east of (32,19), then walked out to (20,19). |
| Earlier Skycup save | Continued a separate pre-change visit to (3,4) at tick 39860. All 2,219 surveyed rows matched. Old visits retain one physical shade provider. A display adapter draws the parts without adding owners to those saves. |

![The two gaps after a full restart](Continue.png)

## Verification scope

The desktop implementation covers the two summit shelters on newly generated maps. It introduces no walkable roof or second rise. Ground buildings and other regions need an explicit review when touched. The alternate 3D catalog uses separate panel and floor aliases. Its appearance was not visually reviewed.

Seven seeds (1, 17, 64, 65, 777, 1729 and 729490642) gave 28 populated summit maps, two rises per map, 112 stair approaches, 3,011 upper cells and 11 cave descents. Tests checked access, safe exits, occupancy, edits, disclosure of neighboring rows, save and reload, and the independent effects of floor and roof damage on cover. The 5 × 4 variant is an automated construction test only.

### Tests on main with the movement update

The isolated Unity EditMode run on top of b5a29687d passed 431 checks with zero failures. The one skipped actor-motion test could not calibrate the runtime allocation counter. A known allocation failed to register, so no zero-allocation claim is possible.

| Suites | Passed |
| --- | ---: |
| SkycupTests, ArchwayArtTilesetTests, StumpCompositionRenderingTests | 48 |
| UpperLevelLayoutTests, DestructionSystemTests | 52 |
| ShadeAwningTests, WayfarerShadeTests | 40 |
| HeartwoodTests, SaltShelfTests, WaystationTests | 54 |
| ToolProcessingGestureTests, FlatPixelActorMotionTests, FlatPixelPatchbearerMotionTests | 237 |

## Desktop cost

Each row compares the previous Skycup build, Joinery alone, then Joinery combined with the movement update in b5a29687d. The arrival clock, camera, inventory visit and three-step samples matched. Times are single observations. They cannot establish a general speedup.

| Event | Writes per pass | Render ms | Fog cells | Fog uploads |
|---|---|---|---|---|
| North scrub arrival | 7221 / 7270 / 7270 | 18.36 / 17.97 / 18.51 | 2000 / 2000 / 2000 | 1 / 1 / 1 |
| Three east presses | 385 / 383 / 463 | 8.76 / 7.76 / 8.03 | 0 / 0 / 0 | 0 / 0 / 0 |
| Inventory return | 6956 / 6948 / 6956 | 9.82 / 8.66 / 10.52 | 0 / 0 / 0 | 0 / 0 / 0 |
| Rim Forest arrival | 7601 / 7650 / 7650 | 11.75 / 9.68 / 10.51 | 2000 / 2000 / 2000 | 1 / 1 / 1 |
| Three west presses | 439 / 439 / 492 | 6.50 / 6.27 / 6.38 | 0 / 0 / 0 | 0 / 0 / 0 |
| East scrub arrival | 7155 / 7204 / 7204 | 8.43 / 6.52 / 6.97 | 2000 / 2000 / 2000 | 1 / 1 / 1 |
| South scrub arrival | 7186 / 7235 / 7235 | 8.59 / 6.57 / 6.80 | 2000 / 2000 / 2000 | 1 / 1 / 1 |

The extra layers cost 49 tile writes on each sampled full arrival. Seven idle windows per build totaled 854, 855 and 854 frames with zero map paints or fog uploads. Each stationary strike took one render pass with no fog upload. The 13 strikes on Joinery alone used 82–89 writes per pass. The 12 strikes on the combined build used 151–158. The combined build also wrote more tiles on both walks. These counts cover the whole view, including moving creatures. They do not isolate a single cost. Movement still checks 2,000 cells per step.

The existing ComputeBuffer warning still appears at shutdown. No extended memory test was run.
