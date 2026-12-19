# Open Mire • where the cutters stood

December 18 • The Sodden • [Coverage](../../../WORLD-VISUAL-PASS.md)

[Sumphold’s boat builders and peat cutters](../../../../Lore/History/02_Geography.md#L69) work on the high ground. The old flood plan sliced three pools with straight clearances. From the center both crossings had little bars of water and no obvious place to stand. The new plan leaves a piece of cut peat above the water. Stand on the grass behind it. Walk around either end for a look at the shore.

## Two plans for seed 65

![Crossing study with the chain above and the fork below](plan.png)

These are the 80 × 25 generation masks before population. Light green holds a crossing open for travel. Olive can take the later huts, camps, stairs or stock. The game draws both as grass. Gold is reeds, teal is bog mire and rust is solid peat.

- **(14,3) at high water.** Enter from the west and cross to the first rise. The two side approaches meet there. Keep the long pool to the south until the near bank turns to peat. There’s a second patch of high grass on the way east.
- **(17,3) at receding water.** The western and eastern approaches both favor the north. Walk the outer bank to bypass the exposed middle. The inside arm dips south and comes back to the peat face. The southern exit branches near the east end.

## Scope

The seed 65 world map has 63 Sodden cells. Exclude the Quiet’s Door, Spivenor, the Drowned Ledger, the three district addresses at (15–17,7) and the runtime points of interest at (17,9) and (19,10). Of the remaining 55, 14 roll OpenMire, 14 ReedMaze, 8 DrownedCopse, 7 PeatCuts, 7 BogFace and 5 Causeway. The two arrivals above were both uncached.

Only fresh OpenMire composition changes. Existing grass, reeds, connected mire, raised peat and their normal sprite, fog, seasonal and damage handling remain in charge. MirePool owns each wet cell, including its native source and bog-mire exposure. Reeds grow in groups on dry margins. No trail marks, extra rewards or new wildlife rules. The rectangular Peat Works and the district circuit have their own builders.

## Where the entrances went wrong

The [plan](../../../../Assets/Scripts/Gameplay/World/Generation/SoddenCompositionPlan.OpenMire.cs) reserves three-cell-wide approaches and the grass apron behind each cut. Water needs a two-by-two patch to survive a pinch. This costs work at creation only. The renderer gets the same native owners as before.

In the first playable plan the cave placement pass still used passability. A pool is passable by wading. A dry flood from the arrival point missed 18 of 41 cave stairs across 73 fully populated chunks on five fixed seeds, including (45,5) at (14,3) and (21,13) at (17,3). [The surface pipeline](../../../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs) now rejects the reserved water and approaches when the actual terrain plan is OpenMire. The usual entrance roll and registration still apply. The same 41 approaches all passed on the rerun.

## Checks

- The [OpenMire tests](../../../../Assets/Tests/EditMode/Gameplay/World/OpenMireTests.cs) started with eight failures. The repeatable checks use seeds 1, 17, 64, 65 and 777 with 15, 15, 15, 14 and 14 ordinary chunks respectively. The first stair check missed 23 of 48 including an extra auto-seeded case. Passing zero to ZoneManager uses the clock, so I excluded that case from the matched totals and removed it from the tests. They check a dry flood, clear reserved approaches, the peat face and shoreline groups. A separate flood with the central stop removed distinguishes the two crossings.
- A lightweight mask probe replayed the plan for the 14 seed 65 addresses against seeds 0–2399 plus 777. These 33,614 plan samples include 10,958 forks. After limiting reed runs and giving sparse shores a second pass, there were 12–80 reed cells and 497–890 wet cells, no isolated dry grass and no overlap between the peat and approach. The probe skipped later builders and did not check each seed’s POI routing. It contributes no map visits.
- The wider initial EditMode run recorded 1,842 passes, two failures and four inconclusive allocation checks. The allocation counters missed their positive controls. Both failures reproduced in an isolated clean checkout of 679b572a6. Sodden tier 2 equipment incidence was 79.3% against 80%. The Peat Works model coverage check listed AbandonedFieldWorkRig and PeatWorksStillCase. The broader baseline loot cases also flagged Grovelands tier 1 and 3 value bounds. Those systems are unchanged.

## Matched foreground comparisons

The isolated Mac player loaded the same seed 65 save twice at 1440 × 900. Controlled map arrival at local (40,12) and daytime clock. Original above, revision below. Both shots use ordinary zoom. The dark areas behind solid peat are unseen terrain. The water itself stays level on all edges.

**(14,3), tick 39660.** The little strips below the chest are gone. The left arm reaches two approaches. The broad central landing looks across the southern flood. 688 to 812 mire cells, 40 reeds in both and eight new solid peat cells.

![Chain before and after](chain.png)

**(17,3), tick 39700.** The earlier strip at the west became a continuous pool. The alternate northern bank runs along its top. The short seven-cell peat cut, an open apron and the grass around the chillcress identify the inner crossing.

![Fork before and after](fork.png)

### Walk the inner arm

Continue restored the center of the fork. At closer zoom a sari-snake closed from the left. Dagger, fist and bleeding ended the fight. Level 2, 42 XP. The player took the fire-moss from the pile.

![Snake before and after combat](fight.png)

Break on (42,10) took the bank through 7, 5, 1 and then zero HP. The standing sprite looks the same between blows. At zero the gap revealed water. The player stepped onto grass in the opening, then into the actual pool at (42,9). Bog mire coated the player. Damage continued on the way out and stopped at 36 HP.

![Bank and sightline before and after removal](breach.png)

![Fight, break, wade and retreat, with menu pauses and level announcement cut](cut.gif)

The dry walk from (38,14) reached the stair at (11,21) in 36 steps at 36 HP. The player passed the boat hook and basket, went north through the fork and followed the outer shore to (43,3) at the same HP. No teleport between the fight, stair and rim. We stood on the stairs without descending.

![Heading west across the grass](walk.gif)

![Steps and landing on the west shore](stairs.png)

The gap is still visible from across the water. Same camera, normal zoom. Day above, controlled night clock below.

![Dry northern bank by day and night](rim.png)

### Desktop renderer

| Seed 65 | Arrival ms | Arrival writes | Four steps, mean ms | Writes per step | Fog cells / uploads across four steps |
|---|---:|---:|---:|---:|---:|
| 14,3 old | 15.45 | 9,607 | 8.49 | 840 | 0 / 0 |
| 14,3 new | 13.20 | 8,852 | 8.50 | 1,137 | 492 / 4 |
| 17,3 old | 10.56 | 8,243 | 7.21 | 699 | 124 / 4 |
| 17,3 new | 9.97 | 8,167 | 7.56 | 1,189 | 680 / 4 |

Each arrival painted all 2,000 cells and uploaded fog once. Four steps west at (14,3) and four east at (17,3) still checked the whole grid on movement. Moving beside the solid bank changed sightlines, increased writes and cost slightly more on the second walk. Both loads measured faster in these single trials. This is not a speedup claim.

Idle measured zero world paints and zero fog uploads over 103 and 103 Unity frames before, 100 and 102 after. The first hit used a 1,008-cell incremental check and 565 writes. Pickup return used 1,022 checks and 630 writes. Neither uploaded fog. A real breach checked 2,000 cells and updated 91 fog cells in one upload. The existing ComputeBuffer disposal warning appeared on exit. The allocation controls cannot establish leak freedom.

### Continue and final checks

Before the change (17,3) held 428 mire cells and 45 reeds. On a new visit it has 571 and 71. Loading the earlier save in the revised player retained its old layout, matching all 2,371 visible survey entries at tick 39740. Loading the new fork before combat matched all 2,281. After the walk and the broken bank, Continue matched all 2,463 at tick 40920, including bare grass at (42,10) and six surviving peat cells.

The focused rerun passed 93 checks including the original two auto-seeded cases. The final five-seed OpenMire suite omits those two. No harness, mask probe or personal save in the build.
