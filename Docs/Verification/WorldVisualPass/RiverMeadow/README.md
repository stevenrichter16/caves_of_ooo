# River Meadow • Reedhook

**December 18 • Spread • seed 65 • fresh visits**

Sill lives on a slow river. The meadows upstream should tell you which bank you saw, whether you took the high path and where you drew water. The old view had an unbroken green floor running into flat dark blocks. The only clue to drinking water was a tiny blue dash.

## Two ways down to the water

![The bend at the same arrival before and after](bend.png)

![The two inlets before and after](inlets.png)

## Why the first path failed

The first version connected two shore positions, the narrow tongue and a back route. Cross links appeared everywhere two stretches touched. The result was a ladder of empty loops with no reason to walk it. Steven spotted this at (11,6). The new rule is to connect two places where someone would actually go. Leave unused grass alone. The inlet tips remain available for a fight or a retreat without advertising an activity there.

![The same landing in the rejected and revised versions](walkway.png)

## What belongs to the bank

The layout starts with the actual wet strip, its dry crossings and the existing count of reeds. It can borrow only the outer cell of a three-deep column. Two rows of the channel stay in place. A reserved approach, lawn or other plant stops the scoop. The generator groups the original reeds along the outer edge and at the shoulders of the openings. A shrine keeps its own four reeds.

The walk is laid out after the game chooses its water source and scatters supplies. A stand beside a real source comes first, then a shrine, storage, forage or stairs. If no second stop is available, an actual border approach serves as the destination. One shortest path crosses the dry clearing. It leaves collision, movement costs and sight rules alone. No one gets extra water. The stone lining belongs to the floor. Marking the source itself failed the encounter's final check during development, so the finished build leaves that owner untouched.

Grass remembers where the channel was made. It takes a single exposed permanent water coating on that same grass to show the new surface. A visitor can stand in front of the water. A hidden neighbor, a dried bed, oil, ice or a temporary spill cannot extend it. Wind and glints use the game's existing sprite animation clock. The banks stay still.

## Walks in the foreground player

At (8,6) I walked east from the same arrival used for the earlier build. The upper end of the trail meets the strongbox at (62,5). The lower end is one dry step above the stone pocket at (39,14).

At (11,6) the draw point is at (3,3), west of the two inlets. The visible route runs from (3,4) to (59,10), beside the shrine at (60,9). The first dagger strike did five damage. A sari-snake and both vipers died in the fight. Poison ran out on the walk.

![First hit beside the path](fight.png)

I followed the path east for 19 steps to the shrine, doubled back and stepped into the water at (45,7). The crossing cost ten ticks, just like the preceding dry step. The player stayed visible. Returning to the draw point took another 53 steps, all on foot. The captures below use a closer zoom. The GIF plays individual steps at five frames per second.

![Walking from the inlets toward the shrine](shrine.gif)

![Entering water at the end of the grassy spur](inlet.png)

## Preflight and corrections

| Question | Evidence | Decision |
|---|---|---|
| Are these fishing banks? | The two assigned encounters are WateringMargin. FishPond does not find a school. The carried Knotflax net offers no cast at the dry banks. | Leave Sill and the stocked ponds separate. No new catches or rights. |
| Can the shoreline provide more water? | Only the draw point holds three drinks. | A stone pocket identifies the real supply. Reeds and glints do not advertise a refill. |
| Should an extra path show a possible tactical route? | The first playtest showed repeated square loops at the inlet and extra paths to nothing. | Use one walk between actual stops. Keep tactical choices open on grass. |
| Does drawing the last water clear the ground? | Rain arrived at tick 40,800 and a wet film remained. | Show the cracked bottom with a damp rim when wet. Keep a separate dry empty frame. |

## Timings and scope

Foreground Mac player in the private Eastbank Glass slot. Seed 65, controlled world arrivals, day clock set to 39,660 before arrival at (8,6), same camera and commands in both runs. No new weather was forced. These are paint counters and short samples. They cannot establish an overall frame rate change. Changes to the wet cells also affect where later rolls can legally land. Supplies, animals and hazards can occupy different positions in a newly made meadow.

| Operation | Mean ms per paint, before → after | Writes per paint | Fog uploads |
|---|---:|---:|---:|
| Arrive at the bend | 5.18 → 4.96 | 6,589 → 6,577 | 1 → 1 |
| Four steps east | 2.17 → 2.28 | 165 → 163 | 0 → 0 |
| Arrive at the inlets | 4.36 → 3.93 | 6,709 → 6,697 | 1 → 1 |
| Four steps west | 2.28 → 2.26 | 198 → 198 | 0 → 0 |
| Stand still at the bend | No paint in either run | 0 → 0 | 0 → 0 |

The first blow checked 63 cells and wrote 32 in one incremental pass. The 19-step walk averaged 2.22 ms and 187 writes with no fog upload. Movement still inspects all 2,000 cells. Returning from the fill menu also checked all 2,000. A clock jump to 46,260 repainted in 3.71 ms without a fog upload. The counters here precede the final correction for the wet empty bowl. No long memory soak.

## Review

- **High • fixed.** The first basin tag touched the sealed source and broke final generation. It now stays on grass. The final tests check the committed encounter and the amount in the real source.
- **High • fixed.** Adjacent stretches of path joined across the grass. The first render contained seven complete two-by-two path squares at (8,6) and ten at (11,6). Both now have zero. Every route in the six-seed set must be connected with exactly two useful ends, no branch and no loop.
- **Medium • fixed.** Wet empty ground could hide the empty pocket under a blue wave. The art now distinguishes a full pool, a wet empty pocket and a dry one.
- **Follow-up.** Earlier saved surveys show a small square at local (23,8) in Flower Meadow (9,9). Inspect that fork on foot. The two previously sampled fallow paths have no two-by-two squares, though the reasons for their endpoints deserve review. Those samples do not certify all earlier paths.

The generator uses the existing composition plan, exploration builder order and dry footpath search. Rendering extends the current field atlas. No biome, action, save field, creature or resource type was added. New geometry applies to eligible cold builds only. Woven Doll, the opening, fixed sites, settlements, legacy generation and other encounter families keep their previous plans.

## Verification

The isolated Unity EditMode run passed all **767** selected checks. It includes generation, final receipts, source policy, movement geometry, fishing, liquid and field art, and prior Spread regressions. The new coverage measures only ordinary eligible river meadows.

| Seed | Shaped reaches | Finite sources |
|---|---:|---:|
| 1 | 10 | 8 |
| 65 | 14 | 11 |
| 817 | 12 | 9 |
| 1729 | 14 | 11 |
| 3391 | 15 | 9 |
| 88041 | 15 | 10 |
| **Total** | **80** | **58** |

The initial tests failed on missing channel and reed markers. An additional visibility test failed on the plain coating, then passed with the shoreline. Checks for useful ends and unbranched dry walks reproduced the path failure before the correction. The final wet-empty test likewise reproduced the lost bowl.

### Water and Continue

The private archive made before the redesign and the new save each reloaded with identical surveyed records, including owners, positions, exposed coatings and volumes. Counts were 2,182 and 2,184 respectively. The latter reopened beside the empty draw point in rain at tick 40,800. The empty menu gave no fill action.

![Full at 40,790 and empty in natural rain after drawing and reloading](drinks.png)

The rain hid the empty lining in the earlier build. Here is the same position at tick 40,800 on either side of the art fix.

![The earlier blue mark and the corrected wet rim](damp.png)

Back at (8,6), after a controlled world arrival, I walked west and south. The second draw raised the flask from nine to twelve while a sari-snake landed a hit for two. In that run, returning from the menu took one 2.11 ms paint, 153 writes and no fog upload. A stationary sample took no paints or uploads. The controlled late clock took one 4.24 ms paint and no fog upload.

### Late wildlife review

The wet magpie had reverted to a blue letter on the water. A new test reproduced the missing body. The three-frame drenched pose tucks its long wing and sheds a drop while retaining the blue status cue. The ordinary native bird stays in use when dry. A different visual ID or a hidden owner remains outside this override.

The follow-up run passed **173 of 174** checks, overlapping the earlier suite. The one failure is an older wildlife fixture that expects a Rotling in seed 64 at (0,0). Its population precondition also failed in the isolated baseline at a68d88cbc with every file from this pass removed. Neither that test nor its population was changed.

The final replay restored the same 2,184 records. With the camera, player and clock matched at (8,6), the magpie and a distant viper picked different steps. The pair below shows the original glyph on the water and the drenched bird to the left of the player. A repeated fill returned from the menu in 2.10 ms, with 157 writes and no fog upload. The later clock change took 4.02 ms. Idle samples again showed no tile paints or fog uploads.

![Before and after the wet magpie fix](wing.png)

![The flask takes the final three drinks from the bend](basin.png)

![The empty bowl under controlled late light](night.png)
