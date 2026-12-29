# Grovelands · a lone elder

At gameplay zoom the player should be able to see the crossing, the mycelial columns and the way through the trees. A tall trunk should stand on its own and still offer cover. The four existing trunk designs keep their original scale.

![A lone tree by the water in 5.0.0](shore.png)

## Where one can grow

A mature sanctuary or reclaiming thicket can have at most one giant. Young fringe, authored sites and underground areas get none. The site comes from the world's original planting. A harvested or fruit-bearing tree never causes a second tree to grow tall.

An elder branch can reach into a third neighboring cell. Ordinary crowns can reach one cell beyond their root. Check four columns to either side, all the way from the root row to the north edge. If any other tree stands in that strip, keep the candidate short. Check the actual zone on entry as well, in case a save contains a different planting. The trunk's central three columns also avoid the main approaches.

## Recognition

The first revision left smaller trees at (54, 5) and (55, 4) behind a giant at (54, 7). One crown covered the player in the trunk cutaway. The final spacing rule leaves this group at ordinary height. Only a crown directly over the player fades to 18% opacity. Creature cover is unchanged.

![The crowded group in 5.0.0, before and after](cluster.png)

In 6.5.0, the steps, sign and columns remain visible in the clearing. See the [prior overlap review](../Overlap/README.md) for the original marks.

![Clearing and mycelial columns in 6.5.0](clearing.png)

## Gameplay checks

Compared with `2471eeab6` in a standalone Mac build using seed 65 and the flat 16 × 24 renderer.

- In [20 generated chunks](generated.csv), 167 of 946 non-fruit trees met the earlier height rule. Six now qualify, all in different chunks. Inspected those six by day and night. No smaller tree shared a backdrop.
- For seven seeds across all 37 wilderness Grovelands chunks, compared the [initial planting](planting.csv) against the original generation code. All 518,000 cells matched, including 14,996 trees. Of 259 plans, 59 offered a clear site before formations, fruit or felling. The old hash selected 2,503 potential sites.
- Visibility, top objects, water, platforms and upper objects matched at all 28,000 cell positions in 14 paired captures. Player positions, inputs and ticks matched through 1,104 frame pairs across the two [clearing walks](../../../../../Tools/FrameStudy/README.md#grovelands-light-and-motion), raised path and riverbank.
- At the west shore in 5.0.0 the player walked from (3, 6) to (8, 6) and back by day and by night, passing behind the tree at (6, 9). All ten steps completed in each run.
- All 463 selected Unity EditMode tests passed. Coverage includes original planting, spacing, conflicting trees in a loaded zone, player overlap, felling, fog, light, movement and interaction.

## Walking performance

One matched timing run per version, separate from recording. Unity 6000.3.4f1 on Apple M5 Metal at 1920 × 1080 with sync enabled. Each period includes 28 steps through 6.5.0. The average is above 60 FPS, with individual frames still exceeding 16.67 ms. These numbers describe this route only. The first new run diverged at night on move 15 and was excluded.

| Version | Walk | Average FPS | p95 ms | Worst ms | Frames over 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: |
| [Before](Before.csv) | Day | 113.86 | 9.185 | 45.85 | 22 |
| [Before](Before.csv) | Night | 113.52 | 9.152 | 33.30 | 25 |
| [After](After.csv) | Day | 112.58 | 9.172 | 50.17 | 23 |
| [After](After.csv) | Night | 112.72 | 9.254 | 33.31 | 23 |
