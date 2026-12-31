# Regression walks at seed 65

Use the [Sodden recording procedure](../README.md) at default zoom, 1920×1080. Keep the same probe, start a new life per table and keep each output separate. All commands below assume this directory. These are controlled recordings. Keep this probe out of timed players.

## Five rendering cases

Stage with `diagnose.py REVISION DISPOSABLE_CLONE` in place of stage.py on both the reviewed revision 901e4fc1a and the candidate. Include Diagnosis.cs in the recorded probe fingerprint. Choose [marks.tsv](marks.tsv) and enable COO_STEPS=1, COO_CONTACTS=1 and COO_ACTIONS=1. Use COO_DESIGN=0 for ordinary sight. Repeat separately with COO_DESIGN=1 for unobstructed footage. The recorder logs the actual visible number count, health, tile, tint and plant channels.

* Travel east up the stair. At (56,9) on the upper floor, n places the zone's Bandfrog immediately north on the span. Command a calls the normal melee resolver with a fixed roll. The camera mark and two damage events are repeatable. This bypasses enemy approach and animation scheduling.
* At the Peat Cuts working end b strikes the board with one point of structural damage, without a turn, presentation gesture or explicit notification from the test. Command f asks for a reference redraw several beats later.
* At the Causeway both waits use the regular clock transition. The recorder places a real seeded BrinePool at the mark if the ground was empty grass. Sample a distant masonry tile at (59,8) before the wait, after it and after f.
* At Bog Face use ordinary movement through the natural stand immediately north of a pool. Confirm the plant remains underfoot before checking the shore channel.

Keep the directory name and its adjacent NAME-player.log together. Run `python3 -B verify.py BEFORE AFTER` for the five paired scenes. This checks the original failures and the corrected results, including every input and camera sample. To reproduce exactly the eight EditMode cases from the independent report, use the following filter. The two existing stair cases are controls.

    SoddenBranchReviewDeckHit|SoddenBranchReviewBridgeTint|SoddenBranchReviewPlank|SoddenBranchReviewReed|SoddenCoatingWithoutGroundContextKeepsTheClimbAndShowsTheActualLoss

The wider filter `SoddenBranchReview|SoddenCoatingWithoutGroundContextKeepsTheClimbAndShowsTheActualLoss` also covers the added deck angles, sight changes, damage bands, dawn and reeds under other creatures. Use the exact eight for the XML comparison before evaluating the expanded group.

Repeat the candidate design capture in a new directory with COO_FULL=1 and use `python3 -B ../match.py --steps --pixels NORMAL FORCED`. Capture video separately with COO_MOVIE=1 and COO_RATE=60. After [export](../export.sh), run `python3 -B ../film.py marks.tsv BEFORE AFTER` to verify clocks, traces, encoding and audio.

## Mineral pools

[Pool walks](pools.tsv) and [the drawdown](stocks.tsv) use the [flask recorder](../flasks.py). Run each row in its own process. Reusing one life for all four passes lets enemies pursue the traveler between marks. Stand at (53,6) in Overworld.14.2.0, fill seven flasks from (53,5), step into the remaining six units, step back, take the last flask and return. The empty bed can still carry a brine coating. The water immediately north and south has separate owners.

Use COO_STEPS=1, COO_CONTACTS=1 and COO_ACTIONS=1. Start with COO_DESIGN=1 and keep each row in a subdirectory named for its first column. Keep the sibling NAME-player.log for each take and put probe.sha1 at the root of each set. Run `python3 -B brine.py stocks.tsv BEFORE AFTER` on the two sets and repeat with pools.tsv. Check the start, clock, route, weather, carried volume and surface stock independently. The player must enter the same pool twice, with six units left and after it is empty. The remaining coating is intentional.

For 60 Hz, also use COO_MOVIE=1 and COO_RATE=60. Export each take, then run `python3 -B ../film.py stocks.tsv BEFORE/sun AFTER/sun --only sun` and repeat for the other names. Review the seventh and eighth transfers at frames 330–355 and 488–520. The inventory records a transfer at command time. The waterline should hold through the reach and change as the flask dips. For the label on a subsequent step, see dusk frames 135–157. Do not time any of these takes.

### Stand in the pool

Run the rows of [underfoot.tsv](underfoot.tsv) separately with the flask recorder. The target stays at (53,5) when the traveler steps north. Six adjacent draws leave 18. The next two draws come from underfoot and leave six and then zero units. Use ordinary sight, record at 60 Hz and pass `--ordinary` to brine.py. Compare frames 410 and 500 with the preceding frame, the reach, the dip and recovery. The cracked bed, connected upper and lower waterlines and the wet highlight beside the boots should agree until the dip. Use drying.tsv to check the first step onto the empty upper basket and marks.tsv's rush row for the natural reeds at Bog Face.

For an isolated stand in the Drowned Copse, run [flanks.tsv](flanks.tsv) at 60 Hz. The traveler enters the reeds at (22,10) from the north and steps out again. Compare the two outside fans with the center occupied. The grass on each side should retain its leaf tips through both steps. Use `python3 film.py --ordinary Review/flanks.tsv <old>/skirts <new>/skirts` from the Sodden tool directory. Both captures must have normal sight, even if the open view happens to expose all 2,000 cells. Drop the switch only when comparing two deliberate full-map surveys.
