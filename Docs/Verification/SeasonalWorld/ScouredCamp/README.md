# The buried flask

December 18 · Beating · Gathering · [The Turning Year, chapter 13](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#drift)

![The old jar, the surviving flask and the hollow left after lifting it](drift-compare.png)

The same view of the Brine Lens, seed 65. Start at 47,8, where the saltbriar flowers in [Flourishing](../DesertBloom/README.md). Walk six steps southeast to the cold fire ring at 53,14. Face southeast toward the blue fragments at 54,15. The paired captures above show the earlier game, dry Gathering in the new game and a turn later.

![One wait uncovers the flask. Taking it leaves the pieces of the broken jar.](drift-open.gif)

The three clips show the moments before a wait, after the wait and after recovery in a private foreground game. I set the clock just before the boundary. One ordinary turn crossed it. The creature next to the jar is a living scorpion. The red flash is a sky-sari bleeding after a counterattack.

## Two approaches

* **Take the first opening.** As the rain ends a little plug shows between the chips. Press C toward it with a scraper in the pack. The action takes one turn and keeps the tool.
* **Leave it to the wind.** After two or three consecutive dry weather windows, the flask is loose enough to lift by hand. Each window lasts 5% of a day. Rain packs sand over an untouched flask. The depth depends on the saved seed, site and year. Waiting beside an enemy still costs real turns.

![Rain, stopper and spent hollow, with the same scorpion nearby](drift-tip.png)

![Early recovery with a scraper](drift-scraper.png)

![Later recovery by hand](drift-hand.png)

[ScouredCampPart](../../../../Assets/Scripts/Gameplay/World/ScouredCampPart.cs) attaches only to the generated broken jar beside the remains of a pitched camp. The surviving flask is separate from the shattered vessel. This is an abandoned find. No inhabited camp, public water, oath, ownership, shade, gas movement or collision rule changed. The Tenth Fire and other protected sites are excluded. [BeatingWildGround](../../../../Assets/Scripts/Gameplay/World/BeatingWildGround.cs) now checks the ground for saltbriar and these finds. A spent mark on the original sand prevents a second recovery even if the jar is removed. An unmodified old save can acquire the same behavior on load.

The weather rule looks back at most two windows. It models dry surface sand at the lip of a jar. The gas simulation reads explicit wind settings which were unset at baseline. This feature does not set them. Broader wind transport, a sieve packet, migrating dunes and the rare Glasswind event remain separate work. The flask has a real existing consumer and no invented new material grade.

## A trip through two seasons

The traveler already had a scraper and a full water flask. The earlier spring save includes a picked ember-fruit. In Gathering, recover the tonic flask, press the fruit into it and choose the worn buckler. Each action costs a turn. Six diagonal steps kept the enemies far enough away to finish all three actions at 26 HP. The exact same item works after the harvest season. Continue showed the empty flask in the pack, the coating on the buckler and no fruit left.

![After Continue, the worn buckler shows 35 additional heat resistance and 100 turns of wear](drift-proof.png)

The longer approaches drew a scorpion and sky-sari. On a branch at 22 HP I ignored a dive warning and spent my next turn lifting the flask. The bird killed the traveler. Moving aside avoided the first dive but another hit killed the traveler on a later turn. Two separate attempts to press the fruit while still in reach also ended in death. These were ordinary enemies from the private save. None was added to defend the find. The successful walk uses a separate branch.

![The lift succeeded, then the dive killed the traveler](drift-danger.png)

![The same hollow after Continue and at dusk in the following Gathering](drift-dusk.png)

## Evidence and limits

Real foreground 1440 × 900 standalone verification sessions using copies of older saves. Dates and weather boundaries were staged with the saved clock. The tools, earlier harvest and creatures came from the test saves. Paused animation cannot award a flask. The game's existing calendar remains unchanged. No personal save, release app or main Editor session was used.

Raw checks are under `~/coo-verification/runs/SoddenShale20261217`. Each comparison below sorts the visible cell and occupant survey on save and after a fresh Continue. Inventory, menus and gear checks were separate.

| Before | Continue | Matching rows | Check |
|---|---|---:|---|
| driftOld | driftHand | 2,501 | Earlier game saved beside the jar. The hand action appeared on Continue. |
| driftTool | driftPress | 2,501 | Scraper, ember-fruit and one recovered flask. |
| driftCalm | driftMake | 2,500 | Lifted by hand, the same flask could take an ember-fruit. |
| driftShort | driftShortBack | 2,500 | Coated buckler. The same spent jar at dusk next Gathering. |
| driftAfter | driftAway | 2,500 | The traveler still had the hand-lifted flask before leaving the area. |

On that last Continue I walked north into 17.12.0, turned south, fought a sky-sari and returned to 53,14 in 17.13.0 at 26 HP. Facing southeast, the player could see “You already recovered the flask.” The menu offered no second pickup. The original flask was still in the pack.

### Rendering

[The 16 × 24 sprites](../../../../Assets/Scripts/Presentation/Rendering/BeatingRelief.Flask.cs) share one texture for 17 frames. The animated tile moves grains between turns. The exposed vessel, early stopper and static hollow use the existing occupant layer. The same weather and visibility predicates drive art, descriptions and interaction. There is no new per-frame drawing loop.

![Normal zoom on the six-step route before and after, with a roaming drifter at different positions](drift-walk.png)

Matched `driftBefore` on 4d7d1fea0 against `driftAfter` on the new code. Same private `desertPicked` save, clock, six diagonal steps, zoom and inventory open and close. Creatures can choose different cells. The walking cost includes those differences. Timings are for the measured environment pass, not frame rate.

| Action | Before | After |
|---|---|---|
| 1 s idle, then 1.5 s filming | 0 environment passes | 0 environment passes |
| Six steps | 15.20 ms, 483 writes per pass, 6 fog uploads | 15.08 ms, 478 writes per pass, 6 fog uploads |
| Inventory return | 16.75 ms, 7,478 writes | 17.01 ms, 7,478 writes |
| Recover by hand | No action | 2.71 ms, 95 cells, 83 writes, 0 fog uploads |

Separately, `driftCalm` crossed the exposure boundary in one wait at 80 cells and 79 writes. `driftShort` used the scraper at 100 cells and 90 writes. Neither uploaded fog. Movement and inventory return still refresh the whole view. No performance gain inferred from these short samples. The existing ComputeBuffer shutdown warning persists. Sustained memory use on other hardware and a complete new-character trip were not tested.

### Tests

The first five [new checks](../../../../Assets/Tests/EditMode/Presentation/Rendering/ScouredCampTests.cs) failed on the earlier game. The first live pass exposed duplicated menu copy and a box-like silhouette. The second pass separated the scattered fragments and shortened the text. Removing the jar after collection also exposed an eviction bug in the first draft. The shared sand check fixed that case. All 51 focused cases passed, including all nine new ones. The hand-only path without a scraper was checked in a native test. The real traveler had a scraper in the pack even when choosing the later hand action.

### Brine warning uncovered by the broader run

The broad run on the flask changes (`driftWide`) passed 2,346 of 2,348. Both failures involved the missing or malformed brine artwork at Overworld.0.8.0. Replacing the flask changes in the isolated copy with the versions from 4d7d1fea0 reproduced exactly those two failures in 224 checks (`driftParent`). The Grovelands use the shared relief renderer for the canopy, but skip the Sodden bank pass. The renderer had treated that canopy support as proof it could suppress the separate liquid warning.

The [bank check](../../../../Assets/Scripts/Presentation/Rendering/PeatWorksRelief.Bank.cs) now requires support for the Sodden pass. `driftSodden` passed both failures and all nine flask tests. It recorded 1,198 passes, zero failures and three inconclusive regional lookup allocation measurements. The counter missed the positive control. Across the broad and follow-up runs, taking the last result per case name gives 3,299 passes and three inconclusive cases. The fallback check submitted tiles in Unity tests. The foreground trips used normal art and preceded this separate fallback fix.
