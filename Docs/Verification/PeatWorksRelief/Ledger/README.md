# One boardwalk across the marsh

Dec 17, 2026 · Desktop Mac player · Unity GameBootstrap · 1440 × 900

## What changed

The Drowned Ledger's southern walk at (29–31,14–24) had three separate strips of paving. The painter ran the north–south slats and east–west slats over one another and added a post to every intersection. Joined rows now share the plank heights across the entire width. The visible ends get rails and occasional ties. Single-width paths going east and west change their timber grain and fasteners along the route. Board masks still depend on the real board, its neighbors and the observer. A traveler can cover it, a gap breaks the run and a hidden board cannot complete a join.

![The same three-wide stretch at the Drowned Ledger on turn 10100 before and after changing the joints](LedgerSpan.png)

The surface review turned up similar repetition beyond the camp. Cutbank's crossing keeps the marked section near the guard. Sumphold's wider landing loses the nested borders. Stone caps run over the grid joints, and the copper straps on the supply houses sit at exposed ends. Spivenor keeps its irregular outcrops and openings. The banks now carry a longer contour through the roots and soil, with fewer regularly spaced stones and rafts of duckweed. Ordinary water stays level. The rectangular basins and raised peat retain their actual shapes.

![Cutbank Crossing at arrival, with a single outside corner](CutbankEdge.png)
![Peat Works bend with a continuous bank on either side of the break](PeatSpan.png)
![The wider landing in remembered terrain at Sumphold](SumpholdDock.png)

![Joined rock edges around the exposed turns at Spivenor](RimEastern.png)

In the original and final arrival images, the mean absolute color change between adjacent columns at the deck's two long internal joints went from 31.29 and 35.96 to zero on the 0–255 scale. The sample uses columns 376–377 and 392–393 from rows 423–675. The ten horizontal grid joins away from the rails measured under 0.5 in the final shot. This describes the sampled wood only. Plank joints and metalwork are still meant to be visible.

## Drowned Ledger

A worn path comes from the original traffic plan, cached once per seed. Only the visible cell supplies a tent, door opening, fixture, person, water or deck. The slate floor and open book separate the reading tent from the dig. The sorter has a pale hood. The Recension scribe carries a book and pen. The prone figure stays distinct from both. A sighted resident's picture also supplies the inspection view. Quiet's Door uses the innkeeper and child appearances already established at Sumphold.

![Inside the tent before and after the camp pass. The crew can move between takes.](LedgerTent.png)

The first Mac playthrough caught a detail the isolated prop case missed. The real site changes the survey line's color at render time. The initial slack line still looked like a stray gray bar. It now hangs visibly between leaning pegs. The temporary and permanent repairs use different lashings and line colors. The latter states were checked with the published render states in tests. I did not complete either repair in play.

![The slack survey line by the well, beside the board leading south](LineAcross.png)

## Evidence

The private run folder is `~/coo-verification/runs/SoddenShale20261217`. The comparison gallery `Boardwalk.html` embeds both original frames for each pair. Private player builds used the separate Eastbank Glass data directory. The test inputs came from verification saves. No personal slot, preference or public build was used.

- The earlier graphics run supplied `soil_court`, `soil_cross`, `soil_town`, `soilWalk` and `soilReeds`. Before the camp change I captured `folioOld` and `fieldOld`. The first local version is `folioNew`, including the exact issue the player saw. `folioDone` and `deckLook` show the next pass.
- The broader pass used `riverSpan` and seven foreground trips. The five entrance comparisons at Peat Works, Cutbank, Sumphold, Spivenor and Drowned Ledger matched all 6,567 visible records across the five pairs. Later moving actors diverge. The gallery compares the same camera and traveler position. In `joinTown` the traveler fought a sari-snake and hit the sandstone wall. In `joinFight` the traveler killed a bandfrog. `joinRim` covers movement, a menu return and five strikes. The walk crosses real boards at (30,14), passes (30,19) and ends at (30,21).
- `span-audit.py` checked 40 world frames from those seven trips for near-black corners and found none. That sample does not cover every seed, player placement, damaged corner or fog state. The separate surface tests inspect explicit neighboring pixels on day and night atlas pages. The previous vine and raised causeway treatments remain separate. Existing footage of cave masonry, shale, water, foliage and the woven walls did not show the repeating framed-cell pattern. No new descent was made.

## Board edges and Continue

The first two restarts exposed a separate problem. On turn 10310 at (30,21), Continue erased much of the approach. At (14,15) on turn 10490 the remembered walk south of the western pool disappeared into fog. The Drowned Ledger was missing from the list of districts that store observations. It now uses its own optional entry in the existing terrain memory format. It records previously seen material and excludes occupants and current activity. Existing saves without that entry can still load. They cannot recover observations they never saved.

![Two visits to the west side after Continue. The explored bridge survives on the right.](MemoryFix.png)

- `deckLook` → `deckReload` and `folioDone` → `folioResumeDone` originally changed 111,969 and 192,740 pixels. I compared the same 1,040 × 600 region of the playfield in each case. After the save change, `spanRecall` → `spanReload` changed 360 pixels by at most two levels per color channel. `spanTent` → `spanReturn` changed 1,299 pixels. The broad fog patches have gone. The 1,642 and 1,232 visible entries respectively match before and after Continue. The two verification save files contain the new observation entry.
- The western route also caught the last visible row turning crosswise when the rest of the boardwalk fell into fog. Two tests failed with this condition on opposite sides. The known material now guides the cut of those planks. The live ends stay capped, and hidden construction or removal cannot change the cut. The additional strips are baked with the other boards. The choice reads at most two adjacent observations on an east–west span.
- The final private player ran `riverEdge`, `riverWalk` and `riverContinue`. I loaded the earlier western save and walked 16 cells east to the crossing. All 1,232 western entries matched. A fresh boardwalk trip, save and Continue matched 1,643 entries. The images differed at 590 pixels, all by at most two levels per channel. In this build the idle sample in each location held 121 frames without a terrain pass or fog upload. The last eight trips added 45 world screenshots to the earlier 40. None of those additional frames had near-black corners in the sampled field.
- `spanDoor` reached (70,7) at the Quiet's Door at dawn. The innkeeper was visible at (70,3). The child appearance was exercised in the renderer tests only.

![The last visible boards hold their orientation as the walkway fades into fog](EdgeStrip.png)

## Test coverage

The first focused runs caught the missing camp art and the visible seams. The first broader run caught two failures after removing the middle board at Cutbank and the Dressing Shelter. The detached boards now use one stable end. The original tests pass without loosening those expectations. The intermediate focused run passed all 267 cases. The final run includes the two new sight boundary cases.

The final Unity EditMode run `river-final` recorded 1,553 passes, zero failures, three inconclusive tests and one skip. Four allocation tests lacked a reliable runtime counter. The run includes six temporary checks of the private clone’s image sheets. Across 8,347 nonempty pictures on the surface, in poses, underground and in pools, no opaque pixel met the near-black cutoff of 10 or below in every channel. Twenty map cases audited 16,229 occupied cells. The extra image-sheet checks lived only in the verification copy. The permanent tests cover day and night joins, hidden neighbors, broken runs, covered boards, tent condition, special appearances and save restoration.

The comparison checks use real desktop game frames and the original test runner. They cover the sampled layouts, lighting and routes. The counts do not establish universal coverage or zero memory allocations.

## Cost

These are the environment renderer's instrumented writes and time per pass. Results vary with actors, visibility, lighting and load. They exclude other parts of the frame.

| Matched group | Earlier writes | Later writes | Earlier ms | Later ms | Later fog uploads |
|---|---:|---:|---:|---:|---:|
| Spivenor, 11 steps | 5,328 | 5,333 | 14.93 | 16.77 | 11 |
| Spivenor, five strikes | 132 | 138 | 17.67 | 14.20 | 0 |
| Spivenor, menu return | 7,910 | 7,922 | 11.94 | 11.52 | 0 |
| Ledger, last nine eastward steps | 5,640 | 5,156 | 25.49 | 8.04 | 9 |
| Reed combat, first strike | 4,902 | 4,901 | 10.65 | 14.40 | 0 |

The Ledger baseline predates its fog sheet. The 11 Spivenor steps really changed sight. The five strikes stayed incremental. The first broad deck sample held 117 idle frames with zero environment passes and no fog upload. The palette bakes its additional strips once. Existing light transitions blend a larger atlas. There is no per-cell texture creation or new per-frame scan. The timing samples show no uniform speedup. The pre-existing ComputeBuffer disposal warning still appears at player shutdown. No claim of leak-free operation.
