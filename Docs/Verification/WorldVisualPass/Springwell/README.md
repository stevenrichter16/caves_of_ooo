# Forkshot and Springwell • December 19

## Forkshot

[Slingshot instructions and recipes](../../../SLINGSHOTS.md) · [Combat Momentum](../../../COMBAT-MOMENTUM.md)

The test player used a private copy of seed 65 at (6,5). I supplied a braced frame with Short blades and Axes launchers, Strength 20, extra carrying capacity, test ammunition and crafting ingredients. The snake and its position came from the grove. The desktop player was in the foreground at 1440 × 900. The close views below use crops of that window.

[Watch the slingshot shots](Forkshot.mp4) · [Desktop measurements](#desktop-performance)

![The slingshot picker with a spiked ball selected](Slingshot.png)

The shot went from (40,12) to a sari-snake at (44,9). The snake received oil and the spent ball was physically present at its feet. The upper bank across the clearing is the same one used in the walk. The movie holds some frames to let the results stay legible. The turn resolves quickly, so the close view shows aiming and the impact flash.

![The shot, oil status and combat log](Impact.png)

![Ranged and Slingshot practice after three shots and Continue](Momentum.png)

### Test coverage

The first crafting test caught the stackable base inherited by the frame and balls. They now have separate identities. The save test checks a spiked, oiled ball beside a plain ball, a braced frame with two different fittings, and class practice. The brew fixture originally looked for an effect part on an empty bottle. It now attaches the resolved mixture as BrewingService does. All 208 final targeted tests passed, including 20 slingshot cases. Combining the latest result for each of the 341 checks in forkshotPractice and forkshotFinal gives 340 passes and one skipped allocation check.

The command tests made all seven launchers through the pack, fitted each to an independent frame, and exercised the brace and Strength threshold. They include a refused stale dip, empty glass, incompatible steel, spikes and a single dose of oil, separate hand and slingshot credit, a recoverable projectile and a finite flask spill. The player footage uses supplied equipment. Fittings are permanent. Tuning values such as Strength 18 and the range increase are initial choices.

The first on-foot pass showed a fallback glyph under the enemy. The green tile and wave stayed after pickup, which identified a separate problem with spilled oil. The equipment catalog now supplies a neutral sprite for dropped gear. The inventory still distinguishes plain, spiked and coated balls. The final art suite passed 103 of 104 checks. The failing check, ItemsWithApprovedArtAreNeverIndexed, flagged Starapple in both the item atlas and the Grovelands windfall catalog. Running the same name-intersection check on the source at 7030d03fa and the isolated build produced exactly that one entry on both. No change to Starapple was included.

### Picking up the shot

In the movie the ball hit for 2 and the snake bled for another 2. I fired a flask holding eight units of oil. Five spilled at (44,9). The snake moved to (43,10), where a hatchet from the second launcher took its last 10 HP. That left the hatchet and the ball on separate cells.

The Continue and recovery frames come from another take with the same starting position and equipment. That time the snake took 2 from the ball and 12 from the hatchet. Both reload checks (wellriseReturn and wellriseSlickBack) matched all 1,818 visible rows of wellriseFire. F3 showed 30 points on each track. I staged a step beside the spill, slipped in the oil, then reached diagonally and took the same ball. The picker still showed its spike. The dip was spent and the oil wore off the traveler.

In the final replay I left the ball in place. The spill declined from five units to four on entry. After eight waits the oil was gone and the ball remained underfoot. At close zoom the grass under spilled oil still makes a slightly darker square where it meets the trail.

![The same spiked ball back in the pack without its oil coating](Recovered.png)

A live film now has its own highlights and keeps the grass beneath it in a grove. The center stays clear for landed items. The marks reuse up to six small tiles per renderer, skip fog and release on teardown. The film check ran 287 tests in forkshotGlint, all passing.

![Oil before and after it dissipates](Spill.png)

## Springwell

[Walk both stairs, harvest above and open the log below](Springwell.mp4)

A grove is a drinking place first. The [grove sign](../../../../Lore/Codex/11_ChoirGroveSign.md) warns travelers about the red growth. Leaving red on the ground as well as above lets them decide whether to harvest on the road, climb to pick, or leave it alone. Nothing new needs to be painted across the ground to point out the choice.

![At (6,5) the basket and one red plant now sit on an upper bank. The other two plants stay below.](Bank.png)

At (6,5), above and below show the same approach with the old and new terrain at tick 39660. The west flight opens towards the log. The inset stair comes down on the south side. The camera-facing roots and trailing moss shade the foot of the bank. The upper basket uses a woven sprite in the final player. The initial comparison used the ordinary inventory icon.

![At (6,4) the younger colony has a long straight bank parallel to the aisle.](Aisle.png)

At (6,4), the bank follows the column aisle. The visit at tick 39690 used the same seed and arrival sequence on both builds. I used a controlled clock, positions and arrivals. At (4,7) I checked the lower tendril near the seep at tick 39730. Eight more comparisons covered (1,8), (2,8), (2,0), (0,2), (0,3), (6,3), (0,5) and (1,7). The first two are new ledger visits.

![Approach, standing above, harvested plant and return to lower ground](Pick.png)

I staged the walk by the west approach at (23,12). Five right steps led across the bank to (28,12). Interact north picked one grove-red at (28,11). Two steps down led to (28,14). Two up and five left got back to the log, which contained a steel blade. I saved again above at (26,12). The video shows actual movement at 24 sampled frames per second. The west foot, upper landing and lower exit are ordinary cells. After Continue in wellriseRidgeBack, all 1,718 visible rows matched the harvest save. Two steps east and two south took the player from (26,12) on the upper bank to (28,14) on the ground with 26 HP throughout.

## Placement checks

Tests used the real populated zones and dry cardinal movement. The five seeds are a sample. The distribution changes with population and visit order.

| Seed | Banks / groves | Speakers above | Storage above | Cave stairs below |
|---|---:|---:|---:|---:|
| 1 | 7/13 | 2 | 2 | 2 |
| 17 | 11/13 | 0 | 6 | 4 |
| 64 | 9/13 | 0 | 4 | 4 |
| 65 | 9/11 | 0 | 6 | 6 |
| 777 | 10/13 | 1 | 3 | 5 |
| All | 46/63 | 3 | 21 | 21 |

Each placed top has a real harvest or a conversation. Two clear stairways connect it to the dry routes. The generator rejects a blocked approach, lost ground access, a covered object behind the lip or a disconnected top. Tests check temporary blockage by a creature, permanent placement refusal, protected supports, harvest, occupied Continue and the protected Woven Doll site. The three raised voices were checked for access and a conversation component. I did not play through those dialogues.

The first test at (0,2) incorrectly assumed the same population when entering it first. The regression now visits (2,0) first, matching the seeded survey. The grove suite in wellriseFinal passed 401 checks and skipped one when the allocation counter was unavailable. Loading the old flat grove from wellriseFlatSave reproduced all 1,814 surveyed visible rows.

## Desktop performance

The first matched arrival at (6,5) went from 5,728 cell writes and 12.15 ms to 5,746 and 16.81 ms. The three westward moves went from 292/314/315 writes to 290/312/313. Each move still checked 2,000 cells. Inventory return went from 5,783 writes and 9.36 ms to 5,775 and 11.03 ms. New-zone painting cost more time. No speedup is claimed. These samples precede the upper basket sprite correction. There were no map passes or fog uploads across 1,493 idle frames in wellriseGold and wellriseHigh. The existing shutdown ComputeBuffer warning remains.

In wellriseFilm the three shots each triggered two incremental passes with no fog upload. The passes averaged 16, 34 and 32 cells checked per pass and 11, 17 and 13 writes respectively. No painting or fog uploads occurred during the 90 sampled idle frames before the fight or the 224 and 250 idle frames in the spill and bank replays. The four steps after loading the upper bank took 9.23–9.37 ms each.
