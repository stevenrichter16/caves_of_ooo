# Regression walks at seed 65

Use the [Sodden recording procedure](../README.md) at default zoom, 1920×1080. Keep the same probe, start a new life per table and keep each output separate. All commands below assume this directory. These are controlled recordings. Keep this probe out of timed players.

## Five rendering cases

Stage with `diagnose.py REVISION DISPOSABLE_CLONE` in place of stage.py on both the reviewed revision 901e4fc1a and the candidate. Include Diagnosis.cs in the recorded probe fingerprint. Choose [marks.tsv](marks.tsv) and enable COO_STEPS=1, COO_CONTACTS=1 and COO_ACTIONS=1. Use COO_DESIGN=0 for ordinary sight. Repeat separately with COO_DESIGN=1 for unobstructed footage. The recorder logs the actual visible number count, health, tile, tint and plant channels.

* Travel east up the stair. At (56,9) on the upper floor, n places the zone's Bandfrog immediately north on the span. Command a calls the normal melee resolver with a fixed roll. The camera mark and two damage events are repeatable. This bypasses enemy approach and animation scheduling.
* At the Peat Cuts working end b strikes the board with one point of structural damage, without a turn, presentation gesture or explicit notification from the test. Command f asks for a reference redraw several beats later.
* At the Causeway both waits use the regular clock transition. The recorder places a real seeded BrinePool at the mark if the ground was empty grass. Sample a distant masonry tile at (59,8) before the wait, after it and after f.
* At Bog Face use ordinary movement through the natural stand immediately north of a pool. Confirm the plant remains underfoot before checking the shore channel.

Keep the directory name and its adjacent NAME-player.log together. Run `python3 -B verify.py BEFORE AFTER` for the five paired scenes. This checks the original failures and the corrected results, including every input and camera sample. The EditMode filter is `SoddenBranchReview|SoddenCoatingWithoutGroundContextKeepsTheClimbAndShowsTheActualLoss`. The independent report’s two existing stair cases are controls.

Repeat the candidate design capture in a new directory with COO_FULL=1 and use `python3 -B ../match.py --steps --pixels NORMAL FORCED`. Capture video separately with COO_MOVIE=1 and COO_RATE=60. After [export](../export.sh), run `python3 -B ../film.py marks.tsv BEFORE AFTER` to verify clocks, traces, encoding and audio.

## Mineral pools

[Pool walks](pools.tsv) and [the drawdown](stocks.tsv) use the [flask recorder](../flasks.py). Run each row in its own process. Reusing one life for all four passes lets enemies pursue the traveler between marks. Stand at (53,6) in Overworld.14.2.0, fill seven flasks from (53,5), step into the remaining six units, step back, take the last flask and return. The empty bed can still carry a brine coating. The water immediately north and south has separate owners.
